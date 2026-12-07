// ============================================================
// RipLog.cs
// ------------------------------------------------------------
// Rip mode's logs (Step 5, group M, Andy 2026-12-04).
//
// Every disc has one folder, <Backup>\Logs\<DISC>\, holding one
// file per kind of log: backup.log, info.log, naming.log,
// player.log, rip.log, and with verbose logging bd_debug.log and
// vlc.log. A file is only ever added to at its end; each session
// (one backup, one info run, one rip, one sitting with the disc
// loaded) starts with a header line. Nothing is merged or moved
// when the disc completes.
//
// A session (RipLogSession) is a TextWriter, so the jobs write to
// it the way they wrote to their own StreamWriters before. It does
// three things with each finished line:
//   - drops MakeMKV's raw data lines unless verbose logging is on;
//   - hands the line to the job's output (Show Output), always,
//     after the same header the log file gets;
//   - queues the line for the log file when Write Log Files is on.
// The queue is written by one background task (RipLogWriter), so a
// job, the player or Apply never waits on the disk, and nothing is
// written on the UI thread.
//
// With Write Log Files off nothing is written at all, the same as
// Remux and Transcode; the output window still shows the lines.
// ============================================================

using System.IO;
using System.Text;
using System.Threading.Channels;

namespace TranscodeTools;

public enum RipLogKind { Backup, Info, Naming, Player, Rip, BdDebug, Vlc }

public static class RipLog
{
    public const string FolderName = "Logs";

    // MakeMKV's robot-mode data lines. They are most of a log's size
    // (measured 2026-12-04: 87% of info.log is SINFO/TINFO) and the app
    // reads what it needs from them into disc.json, so they are kept
    // only with verbose logging. MSG lines, MakeMKV's own messages,
    // are always kept.
    private static readonly string[] RawPrefixes =
        { "SINFO:", "TINFO:", "CINFO:", "DRV:", "PRGC:", "PRGT:", "TCOUNT:" };

    public static bool Enabled => AppSettings.Instance.WriteLogFiles;
    public static bool Verbose => Enabled && AppSettings.Instance.RipVerboseLogging;

    public static string Folder(string backupFolder, string disc) =>
        Path.Combine(backupFolder, FolderName, disc);

    public static string FileName(RipLogKind kind) => kind switch
    {
        RipLogKind.Backup  => "backup.log",
        RipLogKind.Info    => "info.log",
        RipLogKind.Naming  => "naming.log",
        RipLogKind.Player  => "player.log",
        RipLogKind.Rip     => "rip.log",
        RipLogKind.BdDebug => "bd_debug.log",
        RipLogKind.Vlc     => "vlc.log",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    public static string PathOf(string backupFolder, string disc, RipLogKind kind) =>
        Path.Combine(Folder(backupFolder, disc), FileName(kind));

    // Whether the disc has any logs, from this session or earlier.
    public static bool HasLogs(string backupFolder, string disc)
    {
        var folder = Folder(backupFolder, disc);
        return Directory.Exists(folder) && Directory.EnumerateFiles(folder).Any();
    }

    public const string DisabledWarning = "Logging is currently disabled, no new logs will be written.";

    // The header's name for each kind: "==== Rip 2026-12-04 12:40:01 ====".
    private static string Title(RipLogKind kind) => kind switch
    {
        RipLogKind.BdDebug => "libbluray",
        RipLogKind.Vlc     => "VLC",
        _                  => kind.ToString(),
    };

    public static bool IsRaw(string line) =>
        RawPrefixes.Any(p => line.StartsWith(p, StringComparison.Ordinal));

    // Opens a session. Whether it writes, and whether it keeps raw
    // lines, is fixed now, so a Preferences change mid-job doesn't
    // leave a log half one way and half the other.
    public static RipLogSession Open(string backupFolder, string disc, RipLogKind kind, JobOutput? output) =>
        new(PathOf(backupFolder, disc, kind), Title(kind), Enabled, Verbose, output);

    // Adds a block of text to a disc's log as one session: used for
    // the player's share of bd_debug.log, copied in when the disc closes.
    public static void AppendBlock(string backupFolder, string disc, RipLogKind kind, string text)
    {
        if (!Enabled || text.Length == 0) return;
        RipLogWriter.Enqueue(PathOf(backupFolder, disc, kind), SessionHeader(Title(kind)) + text);
    }

    internal static string SessionHeader(string title) =>
        HeaderLine(title) + Environment.NewLine;

    internal static string HeaderLine(string title) =>
        $"==== {title} {DateTime.Now:yyyy-MM-dd HH:mm:ss} ====";
}

// One session of one log. Thread safe: MakeMKV's output and error
// streams write to it from two threads.
public sealed class RipLogSession : TextWriter
{
    private readonly object _gate = new();
    private readonly StringBuilder _partial = new();
    private readonly string _path;
    private readonly string _title;
    private readonly bool _write;
    private readonly bool _verbose;
    private readonly JobOutput? _output;
    private bool _started;
    private bool _outputStarted;
    private bool _closed;

    internal RipLogSession(string path, string title, bool write, bool verbose, JobOutput? output)
    {
        _path    = path;
        _title   = title;
        _write   = write;
        _verbose = verbose;
        _output  = output;
    }

    public override Encoding Encoding => Encoding.UTF8;

    // True when this session keeps the player's Debug lines and
    // MakeMKV's raw lines.
    public bool Verbose => _verbose;

    public override void Write(char value)
    {
        lock (_gate)
        {
            if (value == '\n') EmitPartial();
            else if (value != '\r') _partial.Append(value);
        }
    }

    public override void Write(string? value)
    {
        if (value == null) return;
        lock (_gate)
        {
            foreach (var c in value)
            {
                if (c == '\n') EmitPartial();
                else if (c != '\r') _partial.Append(c);
            }
        }
    }

    public override void WriteLine(string? value)
    {
        lock (_gate)
        {
            Write(value);
            EmitPartial();
        }
    }

    public override void WriteLine() => WriteLine(string.Empty);

    private void EmitPartial()
    {
        var line = _partial.ToString();
        _partial.Clear();
        if (_closed) return;
        if (!_verbose && RipLog.IsRaw(line)) return;
        // The header goes in with the first line, in the output and the
        // file alike, so a session that prints nothing leaves nothing
        // behind.
        if (_output != null)
        {
            if (!_outputStarted) _output.Add(RipLog.HeaderLine(_title));
            _outputStarted = true;
            _output.Add(line);
        }
        if (!_write) return;
        var text = _started ? line + Environment.NewLine
                            : RipLog.SessionHeader(_title) + line + Environment.NewLine;
        _started = true;
        RipLogWriter.Enqueue(_path, text);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lock (_gate)
            {
                if (_partial.Length > 0) EmitPartial();
                _closed = true;
            }
        }
        base.Dispose(disposing);
    }
}

// The one background task that writes every Rip log. Lines are
// queued and written in batches, each file opened once per batch.
public static class RipLogWriter
{
    private sealed record Item(string? Path, string? Text, TaskCompletionSource? Flushed);

    private static readonly Channel<Item> Queue = Channel.CreateUnbounded<Item>(
        new UnboundedChannelOptions { SingleReader = true });
    private static readonly HashSet<string> Reported = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object StartGate = new();
    private static Task? _worker;

    // Raised (on the writer's thread) the first time a file can't be
    // written, with its path and the reason.
    public static event Action<string, string>? Failed;

    public static void Enqueue(string path, string text)
    {
        EnsureStarted();
        Queue.Writer.TryWrite(new Item(path, text, null));
    }

    // Completes once everything queued before it has been written.
    // The app waits on it at close so no line is lost.
    public static Task FlushAsync()
    {
        EnsureStarted();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Queue.Writer.TryWrite(new Item(null, null, done));
        return done.Task;
    }

    private static void EnsureStarted()
    {
        lock (StartGate)
            _worker ??= Task.Run(RunAsync);
    }

    private static async Task RunAsync()
    {
        var batch   = new Dictionary<string, StringBuilder>(StringComparer.OrdinalIgnoreCase);
        var flushes = new List<TaskCompletionSource>();
        while (await Queue.Reader.WaitToReadAsync())
        {
            while (Queue.Reader.TryRead(out var item))
            {
                if (item.Flushed != null)
                {
                    flushes.Add(item.Flushed);
                    break;   // write what came before the flush, then complete it
                }
                if (!batch.TryGetValue(item.Path!, out var text))
                    batch[item.Path!] = text = new StringBuilder();
                text.Append(item.Text);
            }
            foreach (var (path, text) in batch)
                Write(path, text.ToString());
            batch.Clear();
            foreach (var flushed in flushes)
                flushed.TrySetResult();
            flushes.Clear();
        }
    }

    private static void Write(string path, string text)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            File.AppendAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            bool first;
            lock (Reported) first = Reported.Add(path);
            if (first) Failed?.Invoke(path, ex.Message);
        }
    }
}

// What a disc's jobs printed this session, kept in memory for Show
// Output: the backup, the info run, each player session and each rip,
// each under its header line. It rolls: nothing clears it, and a disc
// keeps it until it is marked complete (the job then starts a new one,
// RipJob.NewOutput) or the app closes (Andy, 2026-12-04). Never read
// back from a log file (Andy: the same as Remux's Run window).
//
// Lines are numbered from the first ever added, so a window can ask
// for what it hasn't shown yet. Past MaxLines the oldest are dropped,
// a batch at a time; only a verbose info run of a big Blu-ray gets
// near it.
public sealed class JobOutput
{
    public const int MaxLines  = 20_000;
    private const int DropBatch = 1_000;

    private readonly object _gate = new();
    private readonly List<string> _lines = new();
    private int _dropped;

    public JobOutput(string name, string backupFolder)
    {
        Name         = name;
        BackupFolder = backupFolder;
    }

    // The disc's name, for the window's title and the Window menu.
    public string Name { get; }

    // The Backup folder the disc is under, for the window's note on
    // whether the disc has logs.
    public string BackupFolder { get; }

    public int Count { get { lock (_gate) return _lines.Count; } }

    // How many of the oldest lines have been dropped past MaxLines.
    public int Dropped { get { lock (_gate) return _dropped; } }

    public void Add(string line)
    {
        lock (_gate) AddLocked(line);
    }

    // Adds the line unless it is already the last one: a job's log
    // usually ends with its own "Failed: ..." line.
    public void AddUnlessLast(string line)
    {
        lock (_gate)
            if (_lines.Count == 0 || _lines[^1] != line) AddLocked(line);
    }

    public void AddRange(JobOutput other)
    {
        var lines = other.Snapshot(0, out _);
        lock (_gate)
            foreach (var line in lines) AddLocked(line);
    }

    private void AddLocked(string line)
    {
        _lines.Add(line);
        if (_lines.Count <= MaxLines + DropBatch) return;
        var drop = _lines.Count - MaxLines;
        _lines.RemoveRange(0, drop);
        _dropped += drop;
    }

    // The lines numbered `from` on, and the number of the first one
    // returned: higher than `from` when older lines have been dropped.
    public List<string> Snapshot(int from, out int first)
    {
        lock (_gate)
        {
            first = Math.Max(from, _dropped);
            var at = first - _dropped;
            return at >= _lines.Count ? new List<string>() : _lines.GetRange(at, _lines.Count - at);
        }
    }
}
