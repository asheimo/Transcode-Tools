// ============================================================
// DiscPlayer.cs
// ------------------------------------------------------------
// Plays a disc backup with libVLC and reports which title the user
// picked once the disc is back on its menu. What both disc types
// share lives here (VLC, keys, menu commands, title list, logging);
// how a pick is decided lives in DvdPicks or BluRayPicks, chosen at
// Open. Close ends the disc so another can be opened on the same
// player.
// ============================================================

using System.IO;
using LibVLCSharp.Shared;

namespace TranscodeTools;

public enum MessageLevel { Info, Debug }
public enum DiscType { Dvd, BluRay }

public sealed class DiscPlayer : IDisposable
{
    private readonly LibVLC _libVLC;
    private readonly SynchronizationContext _ui;
    private readonly BdLogReader _bdLog;
    private readonly Dictionary<int, string> _titleNames = new();
    private IDiscPicks? _picks;
    private int _timeTickPending; // 1 while a time tick is queued on the UI thread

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
    // One line of VLC's own log, with DebugLogs on; raised on VLC's threads.
    public event Action<string>? VlcLog;

    public DiscPlayer(bool debugLogs)
    {
        _ui = SynchronizationContext.Current
            ?? throw new InvalidOperationException("DiscPlayer must be created on the UI Thread.");
        DebugLogs = debugLogs;
        // libbluray's debug log goes in the app's folder, beside the exe (the
        // app is portable, group M). libbluray takes the path as ANSI text
        // (BdLogReader), so a folder name outside the system code page would
        // not reach it.
        _bdLog = new BdLogReader(Path.Combine(App.DataFolder, "bd_debug.log"), SendMessage);
        _bdLog.Failed += ex => Failed?.Invoke(ex);

        Core.Initialize(FindLibVlcFolder());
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
    }

    public void Open(string isoPath)
    {
        // MakeMKV writes a Blu-ray backup as a BDMV folder and a DVD backup as an .iso file
        DiscType = Directory.Exists(Path.Combine(isoPath, "BDMV")) ? DiscType.BluRay : DiscType.Dvd;
        if (DiscType == DiscType.BluRay)
        {
            _picks = new BluRayPicks(isoPath, MediaPlayer, SendMessage, _bdLog, TopMenu);
            _bdLog.Start();
        }
        else
        {
            _picks = new DvdPicks(MediaPlayer, SendMessage);
        }
        _picks.BackOnMenu += result => BackOnMenu?.Invoke(WithNames(result));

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
        await Task.Run(() => MediaPlayer.Stop());
        _bdLog.Stop();
        var bluRay = _picks is BluRayPicks;
        _picks?.Dispose();
        _picks = null;
        _titleNames.Clear();
        return bluRay ? _bdLog.ReadSession() : "";
    }

    // Skips the playing Blu-ray playlist to 1 s before its end. No key is mapped to it yet.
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
    // uses it; no key is mapped to it yet.
    public void TopMenu()
    {
        SendMessage(MessageLevel.Info, "top menu");
        MediaPlayer.Title = 0;
    }

    public void Navigate(NavigationMode mode)
    {
        SendMessage(MessageLevel.Debug, $"navigate {mode}");
        if (mode == NavigationMode.Activate)
            _picks?.OnEnter();
        MediaPlayer.Navigate((uint)mode);
    }

    public void Dispose()
    {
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
        _ui.Post(_ => SendMessage(MessageLevel.Debug, $"chapter -> {chapter}"), null);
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

    // Core.Initialize() alone only looks beside the exe (AppContext.BaseDirectory). A single-file
    // publish unpacks VLC to a temp folder instead, so after the exe's folder also look through the
    // native DLL search directories .NET reports. Core.Initialize(dir) wants the folder that holds
    // libvlc.dll itself.
    private static string FindLibVlcFolder()
    {
        var searched = new[] { AppContext.BaseDirectory }
            .Concat(((string?)AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES") ?? "")
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            .ToArray();
        foreach (var dir in searched)
        {
            var folder = Path.Combine(dir, "libvlc", "win-x64");
            if (File.Exists(Path.Combine(folder, "libvlc.dll")))
                return folder;
        }
        throw new InvalidOperationException(
            $"libvlc\\win-x64\\libvlc.dll not found in the exe folder or any native DLL search directory: {string.Join("; ", searched)}");
    }
}
