// ============================================================
// BluRayPicks.cs
// ------------------------------------------------------------
// Blu-ray: picks and skips are decided per playlist, from libbluray's
// log (BdLogReader). After Enter, the first content playlist (time
// search allowed) is the pick; once its start position is settled it
// is matched and skipped to 1 s before its end. With none, a playlist
// that blocks time search but is one of the record's checked titles is
// held as the pick (the longest, if more than one plays) and skipped
// like any other pick; it is the pick once the disc is back on a menu
// (HeldPick). Start-up asks for the
// top menu until the disc takes it or a playlist is seen to loop (the
// menu is reached); after an Enter only while non-content
// plays (warnings, logos, trailers), since a pick lands on content, and a
// non-content playlist that blocks that call is skipped (SkipNonContent).
// After a pick comes back, until the next Enter, a non-content playlist
// that is neither the menu the pick was made from nor carries menu
// graphics is skipped too (SkipAfterPick). Before the first Enter, a
// non-content playlist with no menu graphics that blocks the call is
// skipped, unless it turns out to loop (SkipBeforeEnter).
// ============================================================

using System.IO;
using LibVLCSharp.Shared;

namespace TranscodeTools;

internal sealed class BluRayPicks : IDiscPicks
{
    private readonly MediaPlayer _mediaPlayer;
    private readonly Action<MessageLevel, string> _send;
    private readonly Action _topMenu;
    private readonly BdLogReader _bdLog;
    private readonly Dictionary<string, MplsPlaylist> _playlistInfo = new(); // every .mpls, decoded at Open
    private readonly IReadOnlySet<string> _checkedPlaylists; // the record's titles that passed the info check
    private readonly Dictionary<string, string> _clipMatches = new(); // playlist -> the checked one-clip playlist it plays (MatchClipPlaylists)
    private readonly List<PlaylistEvent> _playlists = new();
    private int _currentTitle;
    private string? _currentPlaylist;
    private bool _enterPressed;     // Enter pressed since the disc was last back on the menu
    private string? _pickPlaylist;  // the first content playlist since Enter
    private int _pickTitle;
    private int _playItem;          // libbluray's current play item (PSR7) in the current playlist
    private bool _pickStartPending; // the pick is waiting for its start position (first seek or play mark)
    private PickStart? _pickStart;
    private string? _heldPick;      // a checked title that blocks time search, played since Enter (HeldPick)
    private int _heldTitle;
    private bool _startMenuPending = true; // start-up: still asking for the top menu
    private bool _startMenuAfterEnter;     // an Enter came during start-up: ask only while non-content plays
    private bool _startMenuSent;           // a start-up menu call has been sent
    private bool _startMenuMasked;         // the disc blocked the last menu call
    private string? _enterPlaylist;        // the playlist playing at the last Enter: the menu a pick is made from
    private bool _afterPick;               // a pick has come back and no Enter since
    private string? _loopCheck;            // a skipped playlist that just ended: does the disc move on from it?
    private readonly HashSet<string> _loops = new(); // playlists seen to loop: menus, never skipped
    private const int SkipTries = 2;       // skips of one playlist before it is left to play
    private string? _skipPlaylist;  // the playlist a skip is on, while it watches it
    private string _skipWhy = "";   // "start-up" or "after the pick", for its lines
    private int _skipTries;
    private int _skipItem;          // the furthest play item reached since the last skip

    public event Action<PickResult>? BackOnMenu;

    public BluRayPicks(string discPath, IReadOnlySet<string> checkedPlaylists, MediaPlayer mediaPlayer,
        Action<MessageLevel, string> send, BdLogReader bdLog, Action topMenu)
    {
        _checkedPlaylists = checkedPlaylists;
        _mediaPlayer = mediaPlayer;
        _send = send;
        _topMenu = topMenu;
        _bdLog = bdLog;
        DecodePlaylists(discPath);
        MatchClipPlaylists();
        _bdLog.PlaylistSelected += OnPlaylist;
        _bdLog.MenuCallMasked += OnMenuCallMasked;
        _bdLog.PlayItemChanged += OnPlayItem;
        _bdLog.PlaylistEnded += OnPlaylistEnded;
        _bdLog.PlayPosition += OnPlayPosition;
    }

    // The log reader outlives this disc, so the subscriptions are removed here
    public void Dispose()
    {
        _bdLog.PlaylistSelected -= OnPlaylist;
        _bdLog.MenuCallMasked -= OnMenuCallMasked;
        _bdLog.PlayItemChanged -= OnPlayItem;
        _bdLog.PlaylistEnded -= OnPlaylistEnded;
        _bdLog.PlayPosition -= OnPlayPosition;
    }

    public void OnEnter()
    {
        _enterPlaylist = _currentPlaylist;
        _afterPick = false;
        if (_startMenuPending && !_startMenuAfterEnter)
        {
            // The Enter may be a start-up screen's (Drunken Master's language) or a pick. A menu call on
            // the pick's playlist would land on the title just picked (BLUES_BROTHERS_DOM, 11-12), so
            // from here the asking goes on only while non-content plays, and ends at the first content
            // playlist (Andy, 2026-12-08)
            _startMenuAfterEnter = true;
            _send(MessageLevel.Info, "start-up: Enter pressed, asking only while non-content plays");
        }
        if (!_enterPressed)
        {
            // Only titles that start after Enter are counted, so the playlist list starts here too
            _enterPressed = true;
            _pickPlaylist = null;
            _heldPick = null;
            _playlists.Clear();
        }
    }

    // A title change only matters as the return to the menu, which is the first title 0 after the
    // pick was skipped. Title 0 before a pick (Enter's drop, interstitials, a start-up chain) leaves
    // Enter counting. Title 0 while the pick still waits for its start position is a drop, not the
    // return: LOGICAL_VOLUME_ID's feature drops to title 0 ~200 ms after its playlist starts, before
    // the player reads the line that settles the start.
    // The pick's title is the one current when its playlist starts; if that is 0 (VLC can report
    // the title after the playlist starts, as on BLUES_BROTHERS_DOM 00300), the first non-zero
    // title while the pick is current is taken. A drop to 0 never replaces it (LOGICAL_VOLUME_ID).
    public void OnTitle(int title)
    {
        if (title == _currentTitle) return;
        _currentTitle = title;
        _send(MessageLevel.Info, $"title {title} started");
        if (title != 0 && _pickPlaylist is not null && _pickTitle == 0)
        {
            _pickTitle = title;
            _send(MessageLevel.Info, $"playlist {_pickPlaylist}: title {title} taken as the pick's title (it was 0 when the playlist started)");
        }
        if (title != 0 && _heldPick is not null && _heldPick == _currentPlaylist && _heldTitle == 0)
        {
            _heldTitle = title;
            _send(MessageLevel.Info, $"playlist {_heldPick}: title {title} taken as its title (it was 0 when the playlist started)");
        }
        if (title != 0 || _pickPlaylist is null) return;
        if (_pickStartPending)
        {
            _send(MessageLevel.Info, $"playlist {_pickPlaylist}: title 0 before its start position, not counted as the menu");
            return;
        }

        var pick = _pickPlaylist;
        var start = _pickStart;
        _pickPlaylist = null;
        _pickStart = null;
        ReportPick(pick, _pickTitle, start);
    }

    // Back on a menu: the pick is reported and the next Enter starts a new one.
    private void ReportPick(string pick, int title, PickStart? start)
    {
        var playlists = _playlists.ToArray();
        _enterPressed = false;
        _heldPick = null;
        _playlists.Clear();
        _send(MessageLevel.Info, $"back on the menu, picked: title {title}, playlist {pick}");
        _afterPick = true;
        var played = new[] { new PlayedTitle(title, _playlistInfo[pick].Length, "") };
        BackOnMenu?.Invoke(new PickResult(DiscType.BluRay, played, pick, start, playlists));
    }

    // A Blu-ray pick is told apart by its playlist, not its chapter
    public void OnChapter(int chapter)
    {
    }

    // Blu-ray skips per playlist (OnPlayPosition / SkipAfterEnter), not on time
    public void OnTimeTick()
    {
    }

    // Jump the playing playlist to 1 s before its end, length taken from its .mpls. The Rip view's
    // S key.
    public void SkipPlaylist()
    {
        if (_currentPlaylist is null)
        {
            _send(MessageLevel.Info, "skip: no playlist playing");
            return;
        }
        if (!_playlistInfo.TryGetValue(_currentPlaylist, out var info))
        {
            _send(MessageLevel.Info, $"skip: playlist {_currentPlaylist} not decoded");
            return;
        }
        var length = info.Length;
        var target = (long)length.TotalMilliseconds - 1000;
        _send(MessageLevel.Info, $"skip: playlist {_currentPlaylist} length {length:hh\\:mm\\:ss}, VLC time {_mediaPlayer.Time} ms -> {target} ms");
        _mediaPlayer.Time = target;
    }

    private void DecodePlaylists(string discPath)
    {
        var rejected = 0;
        foreach (var file in Directory.EnumerateFiles(Path.Combine(discPath, "BDMV", "PLAYLIST"), "*.mpls"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            try
            {
                _playlistInfo[name] = MplsReader.Read(file);
            }
            catch (InvalidDataException ex)
            {
                rejected++;
                _send(MessageLevel.Info, $"playlist {name} rejected: {ex.Message}");
            }
        }
        var content = _playlistInfo.Values.Count(p => !p.BlocksTimeSearch);
        _send(MessageLevel.Info, $"decoded {_playlistInfo.Count} playlists, {content} content (time search allowed), {rejected} rejected");
    }

    // A playlist the disc plays that is essentially one checked title's clip (Andy, 2026-12-22, rule (a)).
    // On 101_DALMATIANS_DE the first bonus feature plays from 00200 (clip 00301, 106.1 s, then clip
    // 00007, 0.3 s), which MakeMKV doesn't list; it lists the clip as a title and the info check checks
    // it against 00404, which plays clip 00301 alone. So 00200 wasn't a checked title and played through.
    // A playlist counts as a checked one-clip playlist when that clip is its main clip
    // (MplsPlaylist.MainClip: played once, its longest item, at least 95% of its length), and it plays
    // the same part of the clip (its length within ClipPartTolerance): 101_DALMATIANS_DE's 00211-00216 each play a 3-8 min
    // part of clip 00305, which 00210 plays whole (2,035 s), and are not 00210. Measured 2026-12-22 over
    // the 21 Blu-ray backups: of the playlists the clip share passes, the rest of each is 0.2-7 s; the
    // next are features after a lead-in of 18 s or more (101_DALMATIANS_DE 00271/00274/00278,
    // HOWARDTHEDUCK 00306), left out, so those still play through; below them, menu loops and Play Alls.
    // With the part check three playlists match on those discs: 101_DALMATIANS_DE 00200 (as 00404) and
    // 00011 (as 00006, the clip after the language pick), JUNGLE_BOOK_DIAMOND_EDITION 00011 (as 00005).
    private static readonly TimeSpan ClipPartTolerance = TimeSpan.FromSeconds(0.1);

    private void MatchClipPlaylists()
    {
        var byClip = new Dictionary<string, (string Playlist, TimeSpan Length)>();
        foreach (var playlist in _checkedPlaylists.OrderBy(p => p, StringComparer.Ordinal))
            if (_playlistInfo.TryGetValue(playlist, out var one) && one.Clips.Count == 1)
                byClip.TryAdd(one.Clips[0], (playlist, one.ClipLengths[0]));

        foreach (var (playlist, info) in _playlistInfo.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (_checkedPlaylists.Contains(playlist) || info.Clips.Count < 2) continue;
            if (info.MainClip() is not { } main || !byClip.TryGetValue(main.Clip, out var match)) continue;
            if ((main.Length - match.Length).Duration() > ClipPartTolerance) continue;

            _clipMatches[playlist] = match.Playlist;
            _send(MessageLevel.Info,
                $"playlist {playlist} plays {match.Playlist}'s clip {main.Clip} ({main.Length.TotalSeconds:0.0} of {info.Length.TotalSeconds:0.0} s): counts as {match.Playlist}");
        }
    }

    // A playlist that ended is no longer watched: libbluray resets PSR7 to 0 when the next opens, and
    // that reset is not the disc pushing back (P-T4, 2026-12-08: read as one, the skip was sent again
    // as the next playlist opened).
    // A skipped playlist that played to its end is then checked for a loop (OnLoopCheck*). Only "End of
    // title" counts: libbluray also logs a "close playlist" while opening the next one, and BB's 00012
    // (selected, closed, selected again) was taken for a loop on it (P-T11, 2026-12-08).
    private void OnPlaylistEnded(bool endOfTitle)
    {
        if (endOfTitle && _skipPlaylist is { } skipped && skipped == _currentPlaylist)
            _loopCheck = skipped;
        _skipPlaylist = null;
    }

    // After a skipped playlist ends, the disc either moves on (a different playlist is selected next:
    // a bumper) or keeps it (the same playlist selected again, or play going on in it - a seek, a play
    // mark or a play item past 0 - before any selection: a menu loop). Measured 2026-12-08 with S on each
    // main menu: BLUES_BROTHERS_DOM 00020 and Picard 00009 are selected again, Drunken Master 00000 is
    // sought back to its start. libbluray's PSR7 reset to 0 comes before the next selection either way,
    // so it decides nothing. A playlist seen to loop is a menu and is never skipped again.
    private void OnLoopCheckSelected(string playlist)
    {
        if (_loopCheck is not { } ended) return;
        _loopCheck = null;
        if (playlist == ended) MarkLoop(ended, "selected again");
    }

    private void OnLoopCheckPlaying(string how)
    {
        if (_loopCheck is not { } ended) return;
        _loopCheck = null;
        MarkLoop(ended, how);
    }

    // A playlist seen to loop is the menu, so start-up has reached it and stops asking. Measured
    // 2026-12-20 on MARVEL_STUDIOS_THUNDERBOLTS_HD: the disc blocked every start-up menu call, so the
    // asking went on after its menu 00149 was seen to loop, and the call it sent when the first extra
    // started was accepted, sending the disc back to the menu instead of playing the extra.
    private void MarkLoop(string playlist, string how)
    {
        if (!_loops.Add(playlist)) return;
        _send(MessageLevel.Info, $"playlist {playlist} loops after its end ({how}): taken as a menu, not skipped again");
        if (!_startMenuPending) return;
        _startMenuPending = false;
        _send(MessageLevel.Info, $"start-up: playlist {playlist} is the menu, no more asking");
    }

    private void OnPlayItem(int item)
    {
        if (item > 0) OnLoopCheckPlaying($"play item {item}");
        _playItem = item;
        WatchSkip(item);
    }

    private void OnPlaylist(string playlist)
    {
        OnLoopCheckSelected(playlist);
        if (playlist == _currentPlaylist) return;
        _currentPlaylist = playlist;
        _playItem = 0; // libbluray resets PSR7 when it opens a playlist
        _skipPlaylist = null;
        _skipTries = 0;
        _playlists.Add(new PlaylistEvent(DateTime.Now, _currentTitle, playlist));
        _send(MessageLevel.Info, $"playlist {playlist} (title {_currentTitle})");
        if (_enterPressed)
            HeldPickBackOnMenu(playlist); // a reported pick ends the Enter, so nothing after Enter runs
        if (_enterPressed)
            SkipAfterEnter(playlist);
        SkipStartUpToMenu(playlist);
        if (_afterPick)
            SkipAfterPick(playlist);
    }

    // After Enter: the first content playlist (time search allowed) is the title the pick calls. Only
    // content is skipped; a playlist that blocks time search (bumpers, interstitials, menus) is left to
    // play, since the disc marks seeking there as not allowed. At its default (RELAXED) level libbluray
    // doesn't block the seek itself (11-06), but on BLUES_BROTHERS_DOM 00053/00055 restarted from the
    // beginning after one.
    // A playlist rejected at Open (DecodePlaylists) is left to play: it is never the pick and never
    // skipped, so everything past this point only sees decoded playlists.
    private void SkipAfterEnter(string playlist)
    {
        if (!_playlistInfo.TryGetValue(playlist, out var info))
        {
            _send(MessageLevel.Info, $"playlist {playlist} left to play, not decoded");
            return;
        }
        if (info.BlocksTimeSearch)
        {
            if (_pickPlaylist is null && IsHeldPickCandidate(playlist, info))
                HoldPick(playlist, info);
            else
                _send(MessageLevel.Info, $"playlist {playlist} left to play (non-content, time search blocked)");
            return;
        }
        if (_pickPlaylist is null)
        {
            if (_heldPick is not null)
            {
                _send(MessageLevel.Info, $"playlist {_heldPick} no longer held: {playlist} allows time search");
                _heldPick = null;
            }
            _pickPlaylist = playlist;
            _pickTitle = _currentTitle;
            _pickStartPending = true;
            _pickStart = null;
            _send(MessageLevel.Info, $"playlist {playlist} is the pick (content, title {_currentTitle}), waiting for its start position");
            return; // skipped once the start position is settled (OnPlayPosition)
        }
        SkipToEnd(playlist);
    }

    // Held pick (Andy, 2026-12-20): on MARVEL_STUDIOS_THUNDERBOLTS_HD only 7 of 333 playlists allow
    // time search and every extra blocks it, so no extra was ever picked. Measured the same day across
    // the Blu-ray backups: no flag in the playlists tells an extra from an intro or a menu clip
    // (subtitles, time search and length each fail on one disc), but the order holds - an extra plays
    // from the menu and the disc goes back to the menu. So after Enter, a playlist that blocks time
    // search is held as the pick when the record's info check passed it, it isn't the menu the Enter
    // was pressed on, hasn't been seen to loop and has no menu graphics. The longest held one stands.
    // It is skipped as soon as it is held, so it returns to the menu like every other pick (Andy,
    // 2026-12-20: first built unskipped, which left the extras playing until S). The skip is the one
    // for playlists that block time search (SkipNonContent: watched for the disc pushing it back,
    // retried once, then left to play), not SkipToEnd's single jump. A held playlist that turns out to
    // be an intro is skipped too, which is what happens to intros anyway. The pick is reported when the
    // disc is back on a menu; a content playlist (time search allowed) after it takes the pick as before. Checked against every
    // Blu-ray pick in the logs (29, SPYxFAMILY, Picard, Thunderbolts): none changes.
    // A playlist that is essentially a checked title's clip counts too (MatchClipPlaylists).
    // Nothing is held while start-up still asks for the top menu (Andy, 2026-12-22): on G51_61173 the
    // Enter on its language screen (00030) was followed by 00006, a 13 s clip that is a checked title,
    // which was held and reported as a pick when the main menu came up. Measured over every player.log:
    // the only held picks reported while start-up was still asking were those two, of G51's 00006; the
    // other 43 came after start-up had ended. 101_DALMATIANS_DE's and JUNGLE_BOOK's 00011 are no longer
    // held (or skipped) at start-up either, so they play their 13 s and 24 s again (Andy accepted).
    private bool IsHeldPickCandidate(string playlist, MplsPlaylist info) =>
        !_startMenuPending &&
        (_checkedPlaylists.Contains(playlist) || _clipMatches.ContainsKey(playlist)) && playlist != _enterPlaylist &&
        !_loops.Contains(playlist) && !info.HasMenuGraphics;

    private void HoldPick(string playlist, MplsPlaylist info)
    {
        if (_heldPick is { } held && _playlistInfo[held].Length >= info.Length)
        {
            _send(MessageLevel.Info, $"playlist {playlist} left to play (time search blocked; {held} is longer and stays held)");
            return;
        }
        _heldPick = playlist;
        _heldTitle = _currentTitle;
        var asMatch = _clipMatches.TryGetValue(playlist, out var match) ? $" (as {match})" : "";
        _send(MessageLevel.Info,
            $"playlist {playlist} blocks time search but is a checked title: held as the pick{asMatch} (title {_currentTitle})");
        SkipNonContent(playlist, "held pick", "held as the pick");
    }

    // A held pick is reported when a menu plays: the playlist the Enter was pressed on, one seen to
    // loop, or one with menu graphics. A playlist that allows time search is content, never a menu,
    // and takes the pick from the held one (SkipAfterEnter): G51_61173's movie 00002 has menu graphics
    // (its pop-up menu), so the held 23 s clip before it (00029) was reported as the pick and the movie
    // played on (2026-12-22). Measured over every player.log: the only held picks reported on a
    // content playlist were those three, all 00029 on 00002. One held as a checked playlist's clip is matched to that
    // playlist, so the Played box finds its title (RipView.TitleForPlaylist).
    private void HeldPickBackOnMenu(string playlist)
    {
        if (_heldPick is not { } held || _pickPlaylist is not null) return;
        if (_playlistInfo.TryGetValue(playlist, out var played) && !played.BlocksTimeSearch) return;
        if (playlist != _enterPlaylist && !_loops.Contains(playlist) &&
            !(_playlistInfo.TryGetValue(playlist, out var info) && info.HasMenuGraphics))
            return;
        var matched = _clipMatches.GetValueOrDefault(held, held);
        var start = new PickStart(0, _playlistInfo[held].Clips[0],
            new[] { new PickCandidate(matched, _playlistInfo[matched].Length) });
        ReportPick(held, _heldTitle, start);
    }

    private void SkipToEnd(string playlist)
    {
        var info = _playlistInfo[playlist];
        if (info.Length < TimeSpan.FromSeconds(1))
        {
            _send(MessageLevel.Info, $"playlist {playlist} left to play (under 1 s)");
            return;
        }
        var target = (long)info.Length.TotalMilliseconds - 1000;
        _send(MessageLevel.Info, $"skipping playlist {playlist} (content) to {TimeSpan.FromMilliseconds(target):hh\\:mm\\:ss}");
        _mediaPlayer.Time = target;
    }

    // The pick's start position is settled: record the clip it started on, match it, then skip.
    // Partway in (play item > 0): the single-clip content playlist(s) of that clip. At the beginning:
    // the pick's own playlist, plus any single-clip content playlist of its first clip when the pick
    // has more than one clip (ambiguous).
    private void OnPlayPosition()
    {
        OnLoopCheckPlaying("seek or play mark");
        if (!_pickStartPending || _pickPlaylist is null) return;
        _pickStartPending = false;

        var pick = _pickPlaylist;
        var clips = _playlistInfo[pick].Clips;
        if (_playItem >= clips.Count)
        {
            _send(MessageLevel.Info, $"playlist {pick}: play item {_playItem} is past its {clips.Count} clips, no match");
            _pickStart = new PickStart(_playItem, "?", Array.Empty<PickCandidate>());
            SkipToEnd(pick);
            return;
        }

        var clip = clips[_playItem];
        var own = _playlistInfo
            .Where(p => p.Key != pick && !p.Value.BlocksTimeSearch && p.Value.Clips.Count == 1 && p.Value.Clips[0] == clip)
            .Select(p => p.Key)
            .OrderBy(p => p, StringComparer.Ordinal);
        var matches = _playItem > 0 ? own.ToList()
            : clips.Count > 1 ? own.Prepend(pick).ToList()
            : new List<string> { pick };
        _pickStart = new PickStart(_playItem, clip,
            matches.Select(p => new PickCandidate(p, _playlistInfo[p].Length)).ToList());
        _send(MessageLevel.Info,
            $"playlist {pick} started on clip {clip} (play item {_playItem}), match: {(matches.Count == 0 ? "none" : string.Join(" or ", matches))}");
        SkipToEnd(pick);
    }

    // Start-up: ask for the top menu as each playlist starts until the disc takes it. A disc can block
    // the call (Drunken Master's language screen does); libbluray logs that as "UO menu call masked"
    // but logs nothing when a call is accepted, so a playlist starting after an unblocked call is what
    // ends the asking. After an Enter, a content playlist (or one not decoded, which can't be told
    // apart) ends it too, and so does a playlist seen to loop, at any time (MarkLoop). Measured 2026-12-08 on BLUES_BROTHERS_DOM: the movie pick plays 00050, 00053,
    // 00055 and 00011 (non-content) before 00800, and the disc blocked every menu call during them, so
    // the pick isn't lost there. A disc that accepted a call there would bounce that pick to the menu
    // once; the accepted call ends the asking, so picking again works.
    private void SkipStartUpToMenu(string playlist)
    {
        if (!_startMenuPending) return;
        if (_startMenuSent && !_startMenuMasked)
        {
            _startMenuPending = false;
            _send(MessageLevel.Info, "start-up: menu call accepted, no more asking");
            return;
        }
        if (_startMenuAfterEnter &&
            (!_playlistInfo.TryGetValue(playlist, out var info) || !info.BlocksTimeSearch))
        {
            _startMenuPending = false;
            _send(MessageLevel.Info, $"start-up: playlist {playlist} after Enter is content (or not decoded), no more asking");
            return;
        }
        _startMenuSent = true;
        _startMenuMasked = false;
        _send(MessageLevel.Info, "start-up: asking for the top menu");
        _topMenu();
    }

    private void OnMenuCallMasked()
    {
        _startMenuMasked = true;
        _send(MessageLevel.Info, "menu call blocked by the disc");
        if (!_startMenuPending || _currentPlaylist is not { } playlist ||
            _skipPlaylist == playlist || _skipTries >= SkipTries) return;
        if (_startMenuAfterEnter)
            SkipNonContent(playlist, "start-up", "non-content, menu call blocked");
        else
            SkipBeforeEnter(playlist);
    }

    // Before the first Enter (Picard's 00006, 29 s of logos), a non-content playlist that blocks the
    // menu call is skipped unless it has menu graphics (a screen waiting for input: Drunken Master's
    // language screen 00002, Picard's menu 00009) or has been seen to loop. A Java menu has no menu
    // graphics (BLUES_BROTHERS_DOM's 00020 is its first playlist): it is skipped once, which cuts its
    // intro, then seen to loop and left alone (Andy, 2026-12-08).
    private void SkipBeforeEnter(string playlist)
    {
        if (!_playlistInfo.TryGetValue(playlist, out var info) || !info.BlocksTimeSearch) return;
        if (info.HasMenuGraphics)
        {
            _send(MessageLevel.Info, $"start-up: playlist {playlist} has menu graphics, left to play");
            return;
        }
        if (_loops.Contains(playlist)) return;
        SkipNonContent(playlist, "start-up", "before any Enter, no menu graphics");
    }

    // After an Enter, while the start-up asking runs, a non-content playlist that blocks the menu call
    // is skipped to 1 s before its end, so less of it plays (Andy, 2026-12-08). The window ends at the
    // first content playlist, where a pick lands, so a pick is never skipped by this. Measured on
    // BLUES_BROTHERS_DOM (2026-12-08): the movie pick's 00050, 00053, 00055 and 00011 all block the
    // call; S on 00050 sent the disc's own program back a play item once, and the second skip held.
    // That skip is SkipNonContent, shared with SkipAfterPick below.

    // After a pick comes back (BLUES_BROTHERS_DOM's movie: bumper 00012, 14 s, before its menu 00020),
    // until the next Enter: a non-content playlist is skipped unless it is the playlist the last Enter
    // was pressed on (the menu the pick was made from: BB 00020, Drunken Master 00000) or has menu
    // graphics (Picard comes back on 00010, not the 00009 it was picked from; both have an IG stream).
    // Not ruled out: a Java disc coming back to a different menu playlist with no IG stream would have
    // that menu skipped (Andy, 2026-12-08: worth the risk; dealt with if it comes up).
    private void SkipAfterPick(string playlist)
    {
        if (!_playlistInfo.TryGetValue(playlist, out var info) || !info.BlocksTimeSearch) return;
        if (playlist == _enterPlaylist)
        {
            _send(MessageLevel.Info, $"after the pick: playlist {playlist} is the menu the pick was made from, left to play");
            return;
        }
        if (info.HasMenuGraphics)
        {
            _send(MessageLevel.Info, $"after the pick: playlist {playlist} has menu graphics, left to play");
            return;
        }
        if (_loops.Contains(playlist))
        {
            _send(MessageLevel.Info, $"after the pick: playlist {playlist} has been seen to loop (a menu), left to play");
            return;
        }
        SkipNonContent(playlist, "after the pick", "non-content");
    }

    private void SkipNonContent(string playlist, string why, string reason)
    {
        if (!_playlistInfo.TryGetValue(playlist, out var info) || !info.BlocksTimeSearch) return;
        var length = info.Length;
        if (length < TimeSpan.FromSeconds(2))
        {
            _send(MessageLevel.Info, $"{why}: playlist {playlist} left to play (under 2 s)");
            return;
        }
        _skipWhy = why;
        _skipPlaylist = playlist;
        _skipTries++;
        _skipItem = _playItem;
        var target = (long)length.TotalMilliseconds - 1000;
        _send(MessageLevel.Info,
            $"{why}: skipping playlist {playlist} ({reason}) to {TimeSpan.FromMilliseconds(target):hh\\:mm\\:ss}, try {_skipTries}");
        _mediaPlayer.Time = target;
    }

    // The disc's own program can push playback back after a skip (BLUES_BROTHERS_DOM 00050: from play
    // item 2 back to 1). A play item lower than the furthest reached since the skip, on the same
    // playlist, is that push: skip again, up to SkipTries, then leave it to play.
    private void WatchSkip(int item)
    {
        if (_skipPlaylist is null || _skipPlaylist != _currentPlaylist) return;
        if (item >= _skipItem)
        {
            _skipItem = item;
            return;
        }
        var playlist = _skipPlaylist;
        if (_skipTries >= SkipTries)
        {
            _skipPlaylist = null;
            _send(MessageLevel.Info,
                $"{_skipWhy}: playlist {playlist} went back to play item {item} after {SkipTries} skips, left to play");
            return;
        }
        _send(MessageLevel.Info, $"{_skipWhy}: playlist {playlist} went back to play item {item} after the skip");
        SkipNonContent(playlist, _skipWhy, "pushed back");
    }
}
