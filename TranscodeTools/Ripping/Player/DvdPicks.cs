// ============================================================
// DvdPicks.cs
// ------------------------------------------------------------
// DVD: a title that starts after Enter is the pick. One second in,
// its length is read from VLC and it is skipped to JumpBeforeEnd
// before its end, so the disc's own end-of-title commands return to
// the menu.
// While VLC has no length yet (0 or less), each later tick asks
// again. Titles under MinPlayedLength still skip but are left out of
// what was played.
//
// A jump that works is back on the menu 0.1-0.6 s later. On the Looney
// Tunes Golden Collection discs a jump can instead be ignored (the
// title plays on from the start; not tied to a title), or, on a title
// made of other titles, land somewhere else entirely (title 34 jumped
// into title 31's cartoon while VLC reported title 34, chapter 2,
// 5:51). VLC's position can't be trusted there, so the jump is judged
// by its result (Andy, 2026-12-18): still on the title 2 s after the
// jump, the disc is sent to its menu, which returns to the menu the
// title was picked from. Where VLC says the title is goes in the log,
// for reference only. Sending the jump again never took (AM-T2: 0 of
// 12), so it isn't tried.
//
// Where the jump aims (Andy, 2026-12-18): it used to aim 1 s before
// VLC's end, which on the Looney Tunes discs is inside the ~2 s of pure
// black that ends every title (measured from the ISO on 11 titles:
// 1.9-2.4 s; title 31 4.3 s), just after the copyright card; that is
// where jumps were ignored or overshot. It aims 3 s before the end,
// about 1 s ahead of the black: every title that had failed then
// returned by itself 1.8-2.1 s later (AM-T6). The menu command waits
// 5 s (the 3 s left to play and 2 s), as a backstop; how long each
// return took is logged. The second of copyright card the user sees
// stays shown (Andy: fine as it is).
//
// A title the disc starts by itself after the pick (Andy, 2026-12-19):
// on Looney Tunes Golden Collection disc 3 the last cartoon (title 15)
// and the Play All (title 1) go on to title 24, a 32 s clip, before the
// menu. Once the pick has a played title, a later title before the menu
// is still skipped, but left out of what was played, so the pick stays
// the one title the user chose. A short title ahead of the pick (under
// MinPlayedLength, never in what was played) doesn't count.
//
// Which chapter the disc started the title on is kept with the pick
// (Andy, 2026-12-23): a title can hold a video per chapter, each with its
// own menu button (DvdParts). It is VLC's last chapter before the skip,
// which moves the chapter itself: on Weird_Al_Yankovic's title 3, started
// on chapter 1, the skip made it 2.
// ============================================================

using LibVLCSharp.Shared;

namespace TranscodeTools;

internal sealed class DvdPicks : IDiscPicks
{
    private const long MinPlayedLength = 20_000; // milliseconds
    private const long JumpBeforeEnd = 3_000;    // milliseconds
    private static readonly TimeSpan BackOnMenuWithin = TimeSpan.FromSeconds(5);

    private readonly MediaPlayer _mediaPlayer;
    private readonly Action<MessageLevel, string> _send;
    private readonly Action _topMenu;
    private readonly List<PlayedTitle> _played = new();
    private int _currentTitle;
    private DateTime _titleStarted;
    private bool _skipDone;
    private bool _lengthWaitLogged; // "no length yet" logged once per title
    private bool _enterPressed;  // Enter pressed since the disc was last back on the menu
    private bool _titleChosen;   // the current title started while _enterPressed was set
    private bool _titleFollows;  // the current title started after the pick already had a played title
    private int? _chapter;       // the current title's chapter, from 1, as VLC last reported it
    private long _length;        // the current title's length, once read
    private bool _jumped;        // the jump was sent for the current title
    private DateTime _jumpSent;  // when it was sent
    private bool _jumpSettled;   // the menu command was sent

    public event Action<PickResult>? BackOnMenu;

    public DvdPicks(MediaPlayer mediaPlayer, Action<MessageLevel, string> send, Action topMenu)
    {
        _mediaPlayer = mediaPlayer;
        _send = send;
        _topMenu = topMenu;
    }

    public void OnEnter()
    {
        _enterPressed = true;
    }

    public void OnTitle(int title)
    {
        if (title == _currentTitle) return;
        if (_jumped && !_jumpSettled)
            _send(MessageLevel.Info, $"title {_currentTitle} ended {(DateTime.Now - _jumpSent).TotalSeconds:0.0} s after the jump");
        _currentTitle = title;
        _titleStarted = DateTime.Now;
        _chapter = null;
        _skipDone = false;
        _lengthWaitLogged = false;
        _jumped = false;
        _jumpSettled = false;

        if (title == 0)
        {
            _enterPressed = false;
            _titleChosen = false;
            if (_played.Count == 0) return;

            var played = _played.ToArray();
            _played.Clear();
            _send(MessageLevel.Info, $"back on the menu, played: {string.Join(",", played.Select(t => t.Number))}, playlist: none");
            BackOnMenu?.Invoke(new PickResult(DiscType.Dvd, played, null, null, Array.Empty<PlaylistEvent>()));
            return;
        }

        _titleChosen  = _enterPressed;
        _titleFollows = _titleChosen && _played.Count > 0;
        _send(MessageLevel.Info, !_titleChosen
            ? $"title {title} started without Enter, left to play"
            : _titleFollows
                ? $"title {title} started by the disc after title {_played[^1].Number}, skipped, not part of the pick"
                : $"title {title} started");
    }

    // VLC counts chapters from 0. It sends -1 for none.
    public void OnChapter(int chapter)
    {
        if (chapter >= 0) _chapter = chapter + 1;
    }

    public void OnTimeTick()
    {
        if (_currentTitle == 0 || !_titleChosen) return;
        if (_skipDone)
        {
            CheckJump();
            return;
        }
        if (DateTime.Now - _titleStarted < TimeSpan.FromSeconds(1)) return;

        var length = _mediaPlayer.Length;
        if (length <= 0)
        {
            if (!_lengthWaitLogged)
            {
                _lengthWaitLogged = true;
                _send(MessageLevel.Info, $"title {_currentTitle}: VLC has no length yet, asking again");
            }
            return;
        }

        _skipDone = true;
        _send(MessageLevel.Info, $"title {_currentTitle} length {TimeSpan.FromMilliseconds(length):hh\\:mm\\:ss}, " +
                                 (_chapter is int chapter ? $"started on chapter {chapter}" : "VLC reported no chapter"));

        if (length >= MinPlayedLength && !_titleFollows)
            _played.Add(new PlayedTitle(_currentTitle, TimeSpan.FromMilliseconds(length), "", _chapter));

        if (length <= JumpBeforeEnd)
        {
            _send(MessageLevel.Info, $"title {_currentTitle} left to play");
            return;
        }

        _length = length;
        Jump();
    }

    // To JumpBeforeEnd before the end of the title.
    private void Jump()
    {
        var target = _length - JumpBeforeEnd;
        _jumped   = true;
        _jumpSent = DateTime.Now;
        _send(MessageLevel.Info, $"title {_currentTitle} skipping to {TimeSpan.FromMilliseconds(target):hh\\:mm\\:ss}");
        _mediaPlayer.Time = target;
    }

    // Still on the title BackOnMenuWithin after the jump: it didn't take.
    // A move to the menu or another title (OnTitle) ends the wait. A title
    // left to play (JumpBeforeEnd or shorter) has no jump to check.
    private void CheckJump()
    {
        if (!_jumped || _jumpSettled || DateTime.Now - _jumpSent < BackOnMenuWithin) return;
        _jumpSettled = true;

        var at = _mediaPlayer.Time;
        _send(MessageLevel.Info,
            $"title {_currentTitle} not back on the menu {BackOnMenuWithin.TotalSeconds:0} s after the jump " +
            $"(VLC reports chapter {_mediaPlayer.Chapter + 1}, {TimeSpan.FromMilliseconds(Math.Max(at, 0)):hh\\:mm\\:ss\\.f} " +
            $"of {TimeSpan.FromMilliseconds(_length):hh\\:mm\\:ss}), sending the disc to its menu");
        _topMenu();
    }

    // DVD has no playlists
    public void SkipPlaylist()
    {
        _send(MessageLevel.Info, "skip: no playlist playing");
    }

    // Nothing subscribed to
    public void Dispose()
    {
    }
}
