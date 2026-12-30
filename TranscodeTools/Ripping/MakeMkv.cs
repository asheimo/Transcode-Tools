// ============================================================
// MakeMkv.cs
// ------------------------------------------------------------
// Running makemkvcon in robot mode (-r) and reading what it
// prints. Shared by every stage that calls MakeMKV: the backup
// (BackupJob) and the info run (MakeMkvInfo); the rip joins them.
//
// Robot mode prints one record per line, "TYPE:field,field,...".
// Every line except PRGV goes to the stage's log (a RipLog session,
// which keeps the raw data lines only with verbose logging), is kept for the
// caller to read, and can be watched as it arrives (onLine). PRGV
// lines arrive many times a second, so they drive progress instead
// of burying the log: the bar for the step running now and the bar
// for the whole run, the two bars MakeMKV's own window shows.
//
// The drive map: which of MakeMKV's drive indexes (disc:N) is which
// drive letter. `backup` takes only disc:N (MakeMKV 2.1.0 refuses
// dev:, AL-T1), and the index differs from machine to machine, so it
// is read from MakeMKV: once in the background, when Rip mode first
// sees the drives, and again when a drive comes or goes (Andy,
// 2026-12-18). The read runs with --noscan, so it lists the drives
// without reading any disc; until then each backup listed them
// itself, reading the disc in every drive, a drive already backing
// up included. Only Backup waits for the map, and only if it is
// still being read. A read that failed is said at Backup, and read
// again there.
// ============================================================

using System.Diagnostics;
using System.IO;
using System.Text;

namespace TranscodeTools;

// A MakeMKV stage that did not finish. The message is shown to the
// user, so it says what happened in plain words.
public sealed class MakeMkvException : Exception
{
    public MakeMkvException(string message) : base(message) { }
}

// Both of MakeMKV's progress bars, each 0..1.
public readonly record struct MakeMkvProgress(double Current, double Total);

public sealed class MakeMkvResult
{
    public int ExitCode { get; set; } = -1;

    // Every line printed except PRGV, in order.
    public List<string> Lines { get; } = new();

    // The text of the last MSG line: what MakeMKV said last, used in
    // a failure's message.
    public string LastMessage { get; set; } = "";
}

public static class MakeMkv
{
    // How long a run's output may take to finish once makemkvcon has
    // exited (RunAsync).
    private static readonly TimeSpan OutputDrainTime = TimeSpan.FromSeconds(5);

    // Runs makemkvcon with `args`, writes its output to `log` and returns
    // what it printed. `onLine`, when given, sees each non-PRGV line as it
    // arrives, on the thread reading MakeMKV's output. Throws
    // MakeMkvException if it cannot be started, OperationCanceledException
    // on cancel (the process is killed and waited for first, so the caller
    // can clean up its files).
    //
    // The run ends when makemkvcon exits, not when its output closes: a
    // process it started can keep the output open after it has gone.
    // MEASURED 2026-12-20, MARVEL_STUDIOS_THUNDERBOLTS_HD: MakeMKV's
    // java.exe stayed running after its info run, the output never
    // closed, and the info step waited on it for good; ending java.exe let
    // it go on. So once makemkvcon has gone, whatever it left running is
    // ended (ProcessJob), and the output gets OutputDrainTime to finish.
    public static async Task<MakeMkvResult> RunAsync(
        string makeMkvPath,
        IReadOnlyList<string> args,
        TextWriter log,
        IProgress<MakeMkvProgress>? progress,
        CancellationToken token,
        Action<string>? onLine = null)
    {
        var psi = new ProcessStartInfo
        {
            FileName               = makeMkvPath,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding  = Encoding.UTF8,
            UseShellExecute        = false,
            CreateNoWindow         = true,
        };
        // ArgumentList quotes each argument itself, so a folder path
        // with spaces needs no hand-built quoting.
        foreach (var a in args) psi.ArgumentList.Add(a);

        log.WriteLine($"> \"{makeMkvPath}\" {string.Join(' ', args.Select(Quote))}");

        var result = new MakeMkvResult();
        var gate   = new object();

        using var process = new Process { StartInfo = psi };

        void OnLine(string? line)
        {
            if (line == null) return;

            if (line.StartsWith("PRGV:", StringComparison.Ordinal))
            {
                if (progress != null && TryReadProgress(line, out var bars))
                    progress.Report(bars);
                return;
            }

            lock (gate)
            {
                log.WriteLine(line);
                result.Lines.Add(line);
                onLine?.Invoke(line);

                if (line.StartsWith("MSG:", StringComparison.Ordinal))
                {
                    var fields = RobotLine.Split(line["MSG:".Length..]);
                    if (fields.Count >= 4) result.LastMessage = fields[3];
                }
            }
        }

        // Each stream's end comes as a null line.
        var outputEnded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var errorEnded  = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var exited      = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        process.OutputDataReceived += (_, e) => { if (e.Data == null) outputEnded.TrySetResult(); else OnLine(e.Data); };
        process.ErrorDataReceived  += (_, e) => { if (e.Data == null) errorEnded.TrySetResult();  else OnLine(e.Data); };
        process.EnableRaisingEvents = true;
        process.Exited += (_, _) => exited.TrySetResult();

        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            throw new MakeMkvException($"MakeMKV could not be started from {makeMkvPath}: {ex.Message}");
        }
        using var job = ProcessJob.Hold(process, "MakeMKV", log.WriteLine);

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        // Not WaitForExitAsync: it also waits for the output to close.
        try
        {
            await exited.Task.WaitAsync(token);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            // Wait for it to be gone, so the caller can delete its files.
            await exited.Task;
            throw;
        }
        job.Dispose();

        try
        {
            await Task.WhenAll(outputEnded.Task, errorEnded.Task).WaitAsync(OutputDrainTime);
        }
        catch (TimeoutException)
        {
            process.CancelOutputRead();
            process.CancelErrorRead();
            lock (gate)
                log.WriteLine($"MakeMKV exited; its output was still held open {OutputDrainTime.TotalSeconds:0} s later " +
                              "(a process it started still has it), so the run ends without it.");
        }

        result.ExitCode = process.ExitCode;
        return result;
    }

    // A non-zero exit, worded with MakeMKV's own last message when it
    // printed one.
    public static MakeMkvException ExitFailure(MakeMkvResult result) =>
        new(result.LastMessage.Length > 0
            ? $"MakeMKV exited with code {result.ExitCode}: {result.LastMessage}"
            : $"MakeMKV exited with code {result.ExitCode}.");

    // PRGV:current,total,max -- current is the bar for the step running now
    // (in a rip, the file being saved), total the bar for the whole run.
    private static bool TryReadProgress(string line, out MakeMkvProgress bars)
    {
        bars = default;
        var parts = line["PRGV:".Length..].Split(',');
        if (parts.Length != 3) return false;
        if (!long.TryParse(parts[0], out var current) ||
            !long.TryParse(parts[1], out var total) ||
            !long.TryParse(parts[2], out var max)) return false;
        if (max <= 0) return false;
        bars = new MakeMkvProgress(Math.Clamp((double)current / max, 0, 1),
                                   Math.Clamp((double)total   / max, 0, 1));
        return true;
    }

    private static string Quote(string arg) => arg.Contains(' ') ? $"\"{arg}\"" : arg;

    // ── Drive map ────────────────────────────────────────────────────

    // Drive letter ("D:") to MakeMKV's index, or why it couldn't be read.
    private sealed record DriveMap(IReadOnlyDictionary<string, int> Indexes, string? Error);

    private static readonly object DriveGate = new();
    private static Task<DriveMap>? _driveMap;
    private static string _driveMapPath = "";

    // Starts a new read of the drive map in the background, replacing the
    // one held. Called when the drive letters change.
    public static void ReadDrives(string makeMkvPath)
    {
        lock (DriveGate)
        {
            _driveMapPath = makeMkvPath;
            _driveMap     = Task.Run(() => ListDrivesAsync(makeMkvPath));
        }
    }

    // Starts a read only when no map is held for this MakeMKV (none read
    // yet, the last one failed, or the path changed in Preferences).
    public static void ReadDrivesIfNeeded(string makeMkvPath)
    {
        lock (DriveGate)
        {
            if (_driveMap != null && _driveMapPath.Equals(makeMkvPath, StringComparison.OrdinalIgnoreCase)) return;
        }
        ReadDrives(makeMkvPath);
    }

    // MakeMKV's index for the drive ("D:"), waiting for a read under way.
    // Throws MakeMkvException when the map couldn't be read (it is read
    // again next time) or doesn't list the drive.
    public static async Task<int> DriveIndexAsync(string makeMkvPath, string driveLetter, CancellationToken token)
    {
        ReadDrivesIfNeeded(makeMkvPath);
        Task<DriveMap> read;
        lock (DriveGate) read = _driveMap!;

        var map = await read.WaitAsync(token);
        if (map.Error != null)
        {
            lock (DriveGate)
            {
                if (ReferenceEquals(_driveMap, read)) _driveMap = null;
            }
            throw new MakeMkvException($"MakeMKV's drive list could not be read: {map.Error}");
        }

        var want = driveLetter.TrimEnd('\\');
        return map.Indexes.TryGetValue(want, out var index)
            ? index
            : throw new MakeMkvException($"MakeMKV did not list drive {want}.");
    }

    // DRV:index,visible,enabled,flags,"drive name","disc name","D:"
    // The docs list six fields; the drive letter is a seventh field seen in
    // real output. Lines with no letter (unused slots) are left out. Never
    // throws, so a read nobody waits for can't fail unseen.
    private static async Task<DriveMap> ListDrivesAsync(string makeMkvPath)
    {
        MakeMkvResult result;
        try
        {
            var args = new[] { "-r", "--noscan", "--cache=1", "info", "disc:9999" };
            result = await RunAsync(makeMkvPath, args, TextWriter.Null, progress: null, CancellationToken.None);
        }
        catch (MakeMkvException ex)
        {
            return new DriveMap(new Dictionary<string, int>(), ex.Message);
        }

        var indexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in result.Lines.Where(l => l.StartsWith("DRV:", StringComparison.Ordinal)))
        {
            var fields = RobotLine.Split(line["DRV:".Length..]);
            if (fields.Count < 7) continue;
            var letter = fields[6].TrimEnd('\\');
            if (letter.Length == 0 || !int.TryParse(fields[0], out var index)) continue;
            indexes[letter] = index;
        }
        return indexes.Count > 0
            ? new DriveMap(indexes, null)
            : new DriveMap(indexes, "MakeMKV did not list any drives.");
    }
}

// Splits the body of a robot-mode line (after "DRV:", "MSG:" ...) into
// fields. Fields are comma-separated; strings are double-quoted, with
// quotes and control characters backslash-escaped inside them.
public static class RobotLine
{
    public static List<string> Split(string body)
    {
        var fields  = new List<string>();
        var current = new StringBuilder();
        bool quoted = false;

        for (int i = 0; i < body.Length; i++)
        {
            char c = body[i];
            if (quoted)
            {
                if (c == '\\' && i + 1 < body.Length) { current.Append(body[++i]); continue; }
                if (c == '"') { quoted = false; continue; }
                current.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { fields.Add(current.ToString()); current.Clear(); }
            else current.Append(c);
        }
        fields.Add(current.ToString());
        return fields;
    }
}
