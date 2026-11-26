// ============================================================
// RipMonitor.cs
// ------------------------------------------------------------
// Measures what a title's rip is held back by, so the data can say
// whether ripping several titles at once would be faster (Andy,
// 2026-11-26: record first; act on it only once the data has been
// looked at). Nothing here changes how the rip runs.
//
// Every 2 seconds while MakeMKV rips a title it samples, for the drive
// the backup is read from and the drive the Output folder is on (one
// drive when both are on the same letter), Windows' LogicalDisk
// counters -- read and write response time, read and write MB/s, idle
// time and queue length -- and the CPU MakeMKV's own process is using,
// in cores (1.00 is one core flat out). A drive near 0% idle with
// rising response times is the limit; MakeMKV at one full core with
// both drives idle much of the time is MakeMKV itself.
//
// Each sample is a row in rip_perf.csv beside rip.log (one row per
// drive per sample, the disc and title on every row), and rip.log gets
// a summary per title. Counters that can't be read (switched off in
// Windows, or an Output folder on a network share with no drive letter)
// are named in rip.log and left out: measuring never stops a rip.
// ============================================================

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace TranscodeTools;

public sealed class RipMonitor
{
    public const string CsvFileName = "rip_perf.csv";

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    private const string CsvHeader =
        "time,disc,title,drive,role,read_ms,write_ms,read_MBps,write_MBps,idle_pct,queue,makemkv_cores";

    private readonly List<DriveCounters> _drives = new();
    private readonly List<string> _problems = new();
    private readonly List<Sample> _samples = new();
    private readonly Stopwatch _clock = new();
    private readonly object _gate = new();

    private Process? _process;
    private TimeSpan _lastCpu;
    private TimeSpan _lastWall;

    private CancellationTokenSource? _stop;
    private Task? _loop;

    // One reading of every drive, and MakeMKV's CPU since the last one.
    private sealed record Sample(DateTime Time, double?[][] Drives, double? Cores);

    public RipMonitor(string backupPath, string outputFolder)
    {
        var backup = DriveLetter(backupPath);
        var output = DriveLetter(outputFolder);

        if (backup == null) _problems.Add($"no disk counters for the backup: {backupPath} has no drive letter");
        if (output == null) _problems.Add($"no disk counters for the Output folder: {outputFolder} has no drive letter");

        if (backup != null && string.Equals(backup, output, StringComparison.OrdinalIgnoreCase))
            AddDrive(backup, "backup+output");
        else
        {
            if (backup != null) AddDrive(backup, "backup");
            if (output != null) AddDrive(output, "output");
        }
    }

    public TimeSpan Elapsed => _clock.Elapsed;

    // MakeMKV's process, once it has started. Its CPU is sampled from then on.
    public void Attach(Process process)
    {
        lock (_gate)
        {
            _process = process;
            _lastCpu  = CpuOf(process) ?? TimeSpan.Zero;
            _lastWall = _clock.Elapsed;
        }
    }

    public void Start()
    {
        _clock.Restart();
        _stop = new CancellationTokenSource();
        var token = _stop.Token;
        _loop = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(Interval);
            try
            {
                while (await timer.WaitForNextTickAsync(token))
                    TakeSample();
            }
            catch (OperationCanceledException) { }
        });
    }

    public async Task StopAsync()
    {
        _clock.Stop();
        if (_stop == null || _loop == null) return;
        _stop.Cancel();
        await _loop;
        _stop.Dispose();
        foreach (var drive in _drives) drive.Dispose();
    }

    // The title's summary for rip.log: time, speed when its file is known,
    // then a line per drive and one for MakeMKV.
    public void WriteSummary(StreamWriter log, int titleNumber, long? bytes)
    {
        var time = _clock.Elapsed;
        var head = $"title {titleNumber}: {time:h\\:mm\\:ss}";
        if (bytes is long b && time.TotalSeconds > 0)
            head += $" for {b:N0} bytes, {b / 1048576.0 / time.TotalSeconds:0.0} MB/s";
        log.WriteLine(head);

        foreach (var problem in _problems)
            log.WriteLine($"  {problem}");

        List<Sample> samples;
        lock (_gate) samples = _samples.ToList();
        if (samples.Count == 0)
        {
            log.WriteLine("  no samples taken (the rip took under 2 seconds)");
            return;
        }

        for (int d = 0; d < _drives.Count; d++)
        {
            var drive = _drives[d];
            var line = new StringBuilder($"  {drive.Letter} ({drive.Role})");
            if (drive.Role.Contains("backup")) line.Append("  read " + Stat(samples, d, DriveCounters.ReadMs, "ms"));
            if (drive.Role.Contains("output")) line.Append("  write " + Stat(samples, d, DriveCounters.WriteMs, "ms"));
            line.Append("  idle " + StatMin(samples, d, DriveCounters.IdlePct, "%"));
            line.Append("  queue " + Stat(samples, d, DriveCounters.Queue, ""));
            log.WriteLine(line.ToString());
        }

        var cores = samples.Where(s => s.Cores.HasValue).Select(s => s.Cores!.Value).ToList();
        log.WriteLine(cores.Count == 0
            ? "  makemkvcon CPU: not read"
            : $"  makemkvcon CPU avg {cores.Average():0.00} cores  peak {cores.Max():0.00}  (of {Environment.ProcessorCount})");
    }

    // Adds this title's samples to rip_perf.csv, with a header when the
    // file is new.
    public void AppendCsv(string path, string disc, int titleNumber)
    {
        List<Sample> samples;
        lock (_gate) samples = _samples.ToList();
        if (samples.Count == 0 || _drives.Count == 0) return;

        var text = new StringBuilder();
        if (!File.Exists(path)) text.AppendLine(CsvHeader);
        foreach (var s in samples)
            for (int d = 0; d < _drives.Count; d++)
            {
                var v = s.Drives[d];
                text.AppendLine(string.Join(",",
                    s.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    Csv(disc), titleNumber.ToString(CultureInfo.InvariantCulture),
                    _drives[d].Letter, _drives[d].Role,
                    Num(v[DriveCounters.ReadMs]), Num(v[DriveCounters.WriteMs]),
                    Num(v[DriveCounters.ReadMBps]), Num(v[DriveCounters.WriteMBps]),
                    Num(v[DriveCounters.IdlePct]), Num(v[DriveCounters.Queue]),
                    Num(s.Cores)));
            }
        File.AppendAllText(path, text.ToString(), Encoding.UTF8);
    }

    private void TakeSample()
    {
        var drives = _drives.Select(d => d.Read()).ToArray();

        double? cores = null;
        lock (_gate)
        {
            if (_process != null && CpuOf(_process) is { } cpu)
            {
                var wall = _clock.Elapsed;
                var span = (wall - _lastWall).TotalSeconds;
                if (span > 0) cores = (cpu - _lastCpu).TotalSeconds / span;
                _lastCpu  = cpu;
                _lastWall = wall;
            }
            _samples.Add(new Sample(DateTime.Now, drives, cores));
        }
    }

    private void AddDrive(string letter, string role)
    {
        try
        {
            _drives.Add(new DriveCounters(letter, role));
        }
        catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException or Win32Exception)
        {
            _problems.Add($"no disk counters for {letter}: {ex.Message}");
        }
    }

    // "F:" for a path on F:, null for one with no drive letter.
    private static string? DriveLetter(string path)
    {
        var root = Path.GetPathRoot(Path.GetFullPath(path)) ?? "";
        return root.Length >= 2 && char.IsLetter(root[0]) && root[1] == ':' ? root[..2].ToUpperInvariant() : null;
    }

    // Null once the process has gone.
    private static TimeSpan? CpuOf(Process process)
    {
        try { return process.TotalProcessorTime; }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { return null; }
    }

    private static string Stat(List<Sample> samples, int drive, int counter, string unit)
    {
        var values = Values(samples, drive, counter);
        return values.Count == 0 ? "not read" : $"avg {values.Average():0.0}{unit} peak {values.Max():0.0}{unit}";
    }

    private static string StatMin(List<Sample> samples, int drive, int counter, string unit)
    {
        var values = Values(samples, drive, counter);
        return values.Count == 0 ? "not read" : $"avg {values.Average():0}{unit} min {values.Min():0}{unit}";
    }

    private static List<double> Values(List<Sample> samples, int drive, int counter) =>
        samples.Select(s => s.Drives[drive][counter]).Where(v => v.HasValue).Select(v => v!.Value).ToList();

    private static string Num(double? value) =>
        value is double v ? v.ToString("0.###", CultureInfo.InvariantCulture) : "";

    private static string Csv(string text) =>
        text.Contains(',') || text.Contains('"') ? $"\"{text.Replace("\"", "\"\"")}\"" : text;

    // One drive letter's LogicalDisk counters.
    private sealed class DriveCounters : IDisposable
    {
        public const int ReadMs    = 0;
        public const int WriteMs   = 1;
        public const int ReadMBps  = 2;
        public const int WriteMBps = 3;
        public const int IdlePct   = 4;
        public const int Queue     = 5;

        public string Letter { get; }
        public string Role   { get; }

        private readonly PerformanceCounter[] _counters;

        public DriveCounters(string letter, string role)
        {
            Letter = letter;
            Role   = role;
            _counters = new[]
            {
                "Avg. Disk sec/Read", "Avg. Disk sec/Write", "Disk Read Bytes/sec",
                "Disk Write Bytes/sec", "% Idle Time", "Avg. Disk Queue Length",
            }.Select(name => new PerformanceCounter("LogicalDisk", name, letter, readOnly: true)).ToArray();

            // A rate counter's first reading is always 0; this one primes them.
            foreach (var counter in _counters) counter.NextValue();
        }

        // Response times in ms, rates in MB/s; a counter that fails reads null.
        public double?[] Read() =>
        [
            Value(ReadMs, 1000), Value(WriteMs, 1000),
            Value(ReadMBps, 1.0 / 1048576), Value(WriteMBps, 1.0 / 1048576),
            Value(IdlePct, 1), Value(Queue, 1),
        ];

        private double? Value(int index, double scale)
        {
            try { return _counters[index].NextValue() * scale; }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { return null; }
        }

        public void Dispose()
        {
            foreach (var counter in _counters) counter.Dispose();
        }
    }
}
