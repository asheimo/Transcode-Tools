// ============================================================
// DiscPlayer.cs
// ------------------------------------------------------------
// Plays a disc backup with libVLC and reports which title the user
// picked once the disc is back on its menu. What both disc types
// share lives here (VLC, keys, menu commands, title list, logging);
// how a pick is decided lives in DvdPicks or BluRayPicks, chosen at
// Open. Close ends the disc so another can be opened on the same
// player.
//
// A picture VLC puts in a window of its own is restarted into the player
// (RestartStrayVideo, group AO, Andy 2026-12-22). On a Blu-ray menu VLC's
// Blu-ray code can show a stand-in picture ("Start background" in vlc.log)
// while the disc's video restarts; when the stand-in still holds the
// player's window, VLC finds it busy and gives the video a top-level window
// instead. Measured on 101_DALMATIANS_DE: 4 of 7 language picks, the
// stand-in gone about 1 s later. Turning the video track off and on once
// the player's window is free brings the video back into it, with the disc
// left where it was (the V-key probe, 2026-12-22 13:06). VLC's window is
// hidden meanwhile (Andy, 2026-12-22), and shown again if the picture is
// left in it. A restart on a still (a Blu-ray start-up image) drops its
// frame: black until the next playlist starts (5 s measured, 13:15).
// ============================================================

using System.Diagnostics;
using System.IO;
using LibVLCSharp.Shared;

namespace TranscodeTools;

public enum MessageLevel { Info, Debug }
public enum DiscType { Dvd, BluRay }
// What became of a disc whose own program failed (DiscPlayer.ProgramFailed): sent to its top menu, the
// disc blocked that call, or it failed again after being sent there once.
public enum ProgramFailure { Returned, MenuBlocked, Repeated }

public sealed class DiscPlayer : IDisposable
{
    private readonly LibVLC _libVLC;
    private readonly SynchronizationContext _ui;
    private readonly BdLogReader _bdLog;
    private readonly Dictionary<int, string> _titleNames = new();
    private IDiscPicks? _picks;
    private int _timeTickPending; // 1 while a time tick is queued on the UI thread

    // A picture in VLC's own window: how long to wait for the player's window to come free, how
    // often to look, and how many restarts one Open gets (Andy, 2026-12-22: to start with).
    private static readonly TimeSpan StrayWait = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan StrayPoll = TimeSpan.FromMilliseconds(100);
    private const int MaxStrayRestarts = 3;

    private readonly IDisposable _strayWatch;
    private int  _openCount;       // which Open a restart belongs to
    private int  _strayRestarts;   // restarts this Open
    private bool _strayPending;    // a restart is waiting for the player's window

    // The disc's program failed (Andy, 2026-12-22): it is sent to its top menu, as the M key does, once
    // per Enter or Open, so a menu that fails again isn't sent there over and over. How long to wait
    // for the disc to block that call before saying it went.
    private static readonly TimeSpan MenuAnswerWait = TimeSpan.FromSeconds(1.5);
    private bool _programFailed;   // sent to its menu since the last Enter or Open
    private bool _returnPending;   // waiting MenuAnswerWait after sending it there
    private bool _repeatReported;  // a failure after that has been reported (one box, not one a failure)
    private bool _menuCallMasked;  // the disc blocked a menu call since the last one sent here

    public MediaPlayer MediaPlayer { get; }
    public DiscType DiscType { get; private set; }

    // Whether VLC was started with its debug messages on (verbose Rip
    // logging). VLC fixes this when it starts, so a change means a new
    // player (RipView.PlayDiscAsync).
    public bool DebugLogs { get; }

    public event Action<PickResult>? BackOnMenu;
    // VLC's title list has been read, with its count (the probe's "N titles", title 0 the menu)
    public event Action<int>? TitlesListed;
    public event Action<MessageLevel, string>? Message;
    // Pick tracking stopped on an error it can't recover from (BdLogReader); raised on the UI thread
    public event Action<Exception>? Failed;
    // The disc's menus need Java and VLC found none, so it plays without them; raised on the UI thread
    public event Action? JavaMissing;
    // The disc's own (Java) program failed and what was done about it, with the exception's text when
    // the log gave it; raised on the UI thread
    public event Action<ProgramFailure, string>? ProgramFailed;
    // One line of VLC's own log, with DebugLogs on; raised on VLC's threads.
    public event Action<string>? VlcLog;

    public DiscPlayer(bool debugLogs)
    {
        _ui = SynchronizationContext.Current
            ?? throw new InvalidOperationException("DiscPlayer must be created on the UI Thread.");
        DebugLogs = debugLogs;
        VlcStart.Prepare();
        _bdLog = new BdLogReader(VlcStart.BdLogPath, SendMessage);
        _bdLog.Failed += ex => Failed?.Invoke(ex);
        _bdLog.JavaMissing += () => JavaMissing?.Invoke();
        _bdLog.ApplicationException += detail => App.Forget(ReturnAfterFailureAsync(detail));
        _bdLog.MenuCallMasked += () => _menuCallMasked = true;

        _libVLC = new LibVLC(enableDebugLogs: debugLogs, "--no-audio");
        if (debugLogs)
            _libVLC.Log += LibVLC_Log;
        MediaPlayer = new MediaPlayer(_libVLC)
        {
            EnableMouseInput = false // every disc is driven by keys, so Enter is the one way to start a title
        };
        MediaPlayer.Playing += MediaPlayer_Playing;
        MediaPlayer.TitleChanged += MediaPlayer_TitleChanged;
        MediaPlayer.ChapterChanged += MediaPlayer_ChapterChanged;
        MediaPlayer.TimeChanged += MediaPlayer_TimeChanged;

        _strayWatch = VideoWindow.WatchStray(window => App.Forget(RestartStrayVideoAsync(window)));
    }

    // `checkedPlaylists`: the playlists ("00800") of the disc record's titles that passed the info
    // run's check, for BluRayPicks; unused on a DVD.
    public void Open(string isoPath, IReadOnlySet<string> checkedPlaylists)
    {
        // MakeMKV writes a Blu-ray backup as a BDMV folder and a DVD backup as an .iso file
        DiscType = Directory.Exists(Path.Combine(isoPath, "BDMV")) ? DiscType.BluRay : DiscType.Dvd;
        if (DiscType == DiscType.BluRay)
        {
            _picks = new BluRayPicks(isoPath, checkedPlaylists, MediaPlayer, SendMessage, _bdLog, TopMenu);
            _bdLog.Start();
        }
        else
        {
            _picks = new DvdPicks(MediaPlayer, SendMessage, TopMenu);
        }
        _picks.BackOnMenu += result => BackOnMenu?.Invoke(WithNames(result));
        _openCount++;
        _strayRestarts = 0;
        _programFailed = false;

        var scheme = DiscType == DiscType.BluRay ? "bluray:///" : "dvd:///";
        var mrl = scheme + isoPath.Replace('\\', '/');
        using var media = new Media(_libVLC, mrl, FromType.FromLocation);
        MediaPlayer.Play(media);
    }

    // Ends the open disc: playback stops, the Blu-ray log reader stops and the disc's pick tracking is
    // dropped, so the next Open starts clean. Safe to call with no disc open. Returns what libbluray
    // logged for the disc (empty for a DVD), for the disc's bd_debug.log.
    // VLC's Stop runs on a worker thread: stopping closes VLC's video window,
    // which the UI thread owns, so a Stop called on the UI thread can wait
    // forever for the UI thread to answer (the Rip view froze that way on
    // 2026-11-26, switching from BLUES_BROTHERS_DOM to Picard). The rest
    // runs back on the caller's (UI) thread once the stop is done. Open only
    // after the returned task has finished.
    public async Task<string> CloseAsync()
    {
        _openCount++;   // a restart still waiting gives up
        await Task.Run(() => MediaPlayer.Stop());
        _bdLog.Stop();
        var bluRay = _picks is BluRayPicks;
        _picks?.Dispose();
        _picks = null;
        _titleNames.Clear();
        return bluRay ? _bdLog.ReadSession() : "";
    }

    // Skips the playing Blu-ray playlist to 1 s before its end. The Rip view's S key.
    public void SkipPlaylist()
    {
        if (_picks is null)
        {
            SendMessage(MessageLevel.Info, "skip: no playlist playing");
            return;
        }
        _picks.SkipPlaylist();
    }

    // The disc's Top Menu (VLC title 0 calls libbluray's bd_menu_call). The Blu-ray start-up skip
    // uses it, and the Rip view's M key.
    public void TopMenu()
    {
        SendMessage(MessageLevel.Info, "top menu");
        MediaPlayer.Title = 0;
    }

    // VLC has opened top-level `window` for the picture (VideoWindow.WatchStray, on the UI thread).
    // Hides it, waits for the stand-in to leave the player's window, then turns the video track off
    // and on, so VLC opens a new video output, which takes the player's window; VLC closes `window`
    // itself. Only one waits at a time; a close, or a new Open, ends the wait. Past StrayWait, or
    // MaxStrayRestarts, the picture is left where VLC put it, and its window is shown again.
    private async Task RestartStrayVideoAsync(IntPtr window)
    {
        if (_picks is null || _strayPending) return;
        if (_strayRestarts >= MaxStrayRestarts)
        {
            SendMessage(MessageLevel.Info, $"VLC opened its own video window: {MaxStrayRestarts} restarts already this load, left in its own window");
            return;
        }

        _strayPending = true;
        try
        {
            var open = _openCount;
            VideoWindow.Hide(window);
            SendMessage(MessageLevel.Info, "VLC opened its own video window: hidden, waiting for the player's window");
            var waited = Stopwatch.StartNew();
            while (VideoWindow.HasVlcWindow(MediaPlayer.Hwnd))
            {
                if (waited.Elapsed >= StrayWait)
                {
                    VideoWindow.Show(window);
                    SendMessage(MessageLevel.Info, $"player's window still busy after {StrayWait.TotalSeconds:0} s: left in its own window, shown again");
                    return;
                }
                await Task.Delay(StrayPoll);
                if (open != _openCount) return;
            }

            var track = MediaPlayer.VideoTrack;
            if (track < 0)
            {
                VideoWindow.Show(window);
                SendMessage(MessageLevel.Info, "player's window free, but no video track playing: nothing restarted, shown again");
                return;
            }
            _strayRestarts++;
            SendMessage(MessageLevel.Info, $"player's window free after {waited.ElapsedMilliseconds} ms: video restarted (track {track}, restart {_strayRestarts} of {MaxStrayRestarts})");
            // On a worker thread, as Stop is: closing the video output closes its window.
            await Task.Run(() =>
            {
                MediaPlayer.SetVideoTrack(-1);
                MediaPlayer.SetVideoTrack(track);
            });
        }
        finally
        {
            _strayPending = false;
        }
    }

    // The disc's program failed (BdLogReader.ApplicationException, on the UI thread). The disc is sent
    // to its top menu once per Enter or Open, and ProgramFailed says whether it went: after
    // MenuAnswerWait without the disc blocking the call, it is taken as sent. Measured on
    // BLUESBROTHERS_UPK1 (2026-12-22): after the movie's end the program threw, the disc sat on the
    // movie's last frame, and M took it back to the menu.
    private async Task ReturnAfterFailureAsync(string detail)
    {
        if (_picks is null) return;
        // libbluray writes every line of the disc's Java output twice (BLUESBROTHERS_UPK1, 2026-12-22:
        // one exception, two "Application exception" lines with the same stamp), so one that comes
        // while the return is still being waited on is the same failure.
        if (_returnPending) return;
        var what = detail.Length > 0 ? $"Application exception: {detail}" : "Application exception";
        if (_programFailed)
        {
            SendMessage(MessageLevel.Info, $"the disc's program failed again ({what}): not sent to its menu again");
            if (!_repeatReported) ProgramFailed?.Invoke(ProgramFailure.Repeated, detail);
            _repeatReported = true;
            return;
        }

        _programFailed = true;
        _repeatReported = false;
        var open = _openCount;
        SendMessage(MessageLevel.Info, $"the disc's program failed ({what}): asking for its top menu");
        _menuCallMasked = false;
        TopMenu();
        _returnPending = true;
        try
        {
            await Task.Delay(MenuAnswerWait);
        }
        finally
        {
            _returnPending = false;
        }
        if (open != _openCount) return;

        var outcome = _menuCallMasked ? ProgramFailure.MenuBlocked : ProgramFailure.Returned;
        SendMessage(MessageLevel.Info, outcome == ProgramFailure.MenuBlocked
            ? "the disc blocked the menu call after its program failed"
            : "menu call after the program failed: not blocked by the disc");
        ProgramFailed?.Invoke(outcome, detail);
    }

    public void Navigate(NavigationMode mode)
    {
        SendMessage(MessageLevel.Debug, $"navigate {mode}");
        if (mode == NavigationMode.Activate)
        {
            _programFailed = false;
            _picks?.OnEnter();
        }
        MediaPlayer.Navigate((uint)mode);
    }

    public void Dispose()
    {
        _strayWatch.Dispose();
        _picks?.Dispose();
        _bdLog.Dispose();
        MediaPlayer.Dispose();
        _libVLC.Dispose();
    }

    private void LibVLC_Log(object? sender, LogEventArgs e) =>
        VlcLog?.Invoke($"{DateTime.Now:HH:mm:ss.fff} {e.Level}: {e.Message}");

    private void MediaPlayer_Playing(object? sender, EventArgs e)
    {
        _ui.Post(_ => ListTitles(), null);
    }

    private void ListTitles()
    {
        var titles = MediaPlayer.TitleDescription;
        SendMessage(MessageLevel.Info, $"{titles.Length} titles");

        foreach (var title in titles)
        {
            var chapters = MediaPlayer.FullChapterDescriptions(title.Id);
            var length = chapters.Sum(c => c.Duration);
            _titleNames[title.Id] = title.Name ?? "";
            var duration = TimeSpan.FromMilliseconds(length);
            SendMessage(MessageLevel.Info, $"{title.Id}: {duration:hh\\:mm\\:ss} {chapters.Length} ch {title.Name}");
        }
        TitlesListed?.Invoke(titles.Length);
    }

    // The picks classes don't see VLC's title list, so the names are added here
    private PickResult WithNames(PickResult result) => result with
    {
        Played = result.Played.Select(t => t with { Name = _titleNames.GetValueOrDefault(t.Number, "") }).ToList()
    };

    private void MediaPlayer_TitleChanged(object? sender, MediaPlayerTitleChangedEventArgs e)
    {
        var title = e.Title;
        _ui.Post(_ => OnTitle(title), null);
    }

    private void OnTitle(int title)
    {
        SendMessage(MessageLevel.Debug, $"title -> {title}");
        _picks?.OnTitle(title);
    }

    private void MediaPlayer_ChapterChanged(object? sender, MediaPlayerChapterChangedEventArgs e)
    {
        var chapter = e.Chapter;
        _ui.Post(_ => OnChapter(chapter), null);
    }

    private void OnChapter(int chapter)
    {
        SendMessage(MessageLevel.Debug, $"chapter -> {chapter}");
        _picks?.OnChapter(chapter);
    }

    private void MediaPlayer_TimeChanged(object? sender, MediaPlayerTimeChangedEventArgs e)
    {
        // VLC can raise TimeChanged ~190,000 times a second (seen when a Blu-ray menu loop ends and
        // stops). Queue a tick only when none is waiting, so the UI queue never holds more than one.
        if (Interlocked.Exchange(ref _timeTickPending, 1) == 1) return;
        _ui.Post(_ =>
        {
            Interlocked.Exchange(ref _timeTickPending, 0);
            _picks?.OnTimeTick();
        }, null);
    }

    private void SendMessage(MessageLevel level, string text)
    {
        Message?.Invoke(level, text);
    }
}
