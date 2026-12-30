// ============================================================
// JobTracker.cs
// ------------------------------------------------------------
// What is being worked on, kept in jobs.json beside the exe (Andy,
// 2026-12-29): every backup, rip, remux and transcode with its folders,
// the status of each of its files, what was agreed to be overwritten and
// where unfinished files are being written.
//
// A job is taken off when it ends, however it ends. The app runs one copy
// at a time, so a job still there at start-up was cut off by a crash, a
// power cut or the app being closed. InterruptedJobs deletes what it left
// unfinished and offers to continue it.
//
// Every change writes the file to disk at once, through a temporary file
// swapped into place. A write that fails (a virus scanner holding the file)
// stops no work: the next change writes everything again.
// ============================================================

using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TranscodeTools;

public enum TrackedKind { Backup, Rip, Remux, Transcode }

public enum TrackedStatus { Waiting, Running, Done, Failed }

// One file of a job: a title of a rip ("3"), a file of a run
// ("Folder\File.mkv"), or a backup's ISO.
public sealed class TrackedItem
{
    public string        Name   { get; set; } = "";
    public TrackedStatus Status { get; set; }

    // Where it is written until it is finished: files, or a folder.
    public List<string> Staged { get; set; } = new();
}

public sealed class TrackedJob
{
    public TrackedKind Kind { get; set; }

    // The Input folder, or the Backup folder of a backup or rip. Output is
    // "" for a backup.
    public string Input  { get; set; } = "";
    public string Output { get; set; } = "";

    // A backup or rip: the disc's name. A backup also has the disc's own
    // label and size, to know it again in a drive.
    public string Disc      { get; set; } = "";
    public string DiscLabel { get; set; } = "";
    public long   DiscBytes { get; set; }

    // The answers given when it started, so continuing asks nothing again.
    // Overwrite: finished files agreed to be replaced, as full paths.
    // OverwriteCompleted, HeldFolders: RunRemux's answers about Completed\.
    // MoveIso: a rip's ISO goes to Completed\ at the end.
    public List<string> Overwrite          { get; set; } = new();
    public List<string> OverwriteCompleted { get; set; } = new();
    public List<string> HeldFolders        { get; set; } = new();
    public bool         MoveIso            { get; set; }
    public bool         TestMode           { get; set; }

    public List<TrackedItem> Items { get; set; } = new();
}

// jobs.json. ToldAbout: leftover files already shown once at start-up.
public sealed class TrackerFile
{
    public List<TrackedJob> Jobs      { get; set; } = new();
    public List<string>     ToldAbout { get; set; } = new();
}

public static class JobTracker
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters    = { new JsonStringEnumConverter() },
    };

    // A rip reports its titles from a worker thread.
    private static readonly Lock Gate = new();
    private static readonly TrackerFile Tracked = Read();

    private static string FilePath => Path.Combine(App.DataFolder, "jobs.json");

    // The jobs found on the list when the app started: the ones cut off.
    public static IReadOnlyList<TrackedJob> Interrupted { get; } = Tracked.Jobs.ToList();

    // Where every job on the list writes its unfinished files.
    public static List<string> Staged
    {
        get { lock (Gate) return Tracked.Jobs.SelectMany(job => job.Items).SelectMany(item => item.Staged).ToList(); }
    }

    // Puts a job on the list. One being continued is there already.
    public static void Begin(TrackedJob job) => Change(() =>
    {
        if (!Tracked.Jobs.Contains(job)) Tracked.Jobs.Add(job);
    });

    public static void End(TrackedJob job) => Change(() => Tracked.Jobs.Remove(job));

    // staged: where the item is being written, when it starts.
    public static void Set(TrackedJob job, string name, TrackedStatus status, IEnumerable<string>? staged = null) => Change(() =>
    {
        var item = job.Items.First(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        item.Status = status;
        item.Staged = staged?.ToList() ?? [];
    });

    // The leftovers not shown before, which are then remembered. Ones that
    // are gone are forgotten.
    public static List<string> NewLeftovers(List<string> leftovers)
    {
        List<string> fresh = [];
        Change(() =>
        {
            fresh = leftovers.Except(Tracked.ToldAbout, StringComparer.OrdinalIgnoreCase).ToList();
            Tracked.ToldAbout = leftovers;
        });
        return fresh;
    }

    private static void Change(Action change)
    {
        lock (Gate)
        {
            change();
            try
            {
                Write();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // See the header: the next change writes it all again.
            }
        }
    }

    // Flushed to the disk itself, since a power cut is one thing it is for.
    private static void Write()
    {
        var temp = FilePath + ".tmp";
        using (var file = File.Create(temp))
        {
            JsonSerializer.Serialize(file, Tracked, JsonOptions);
            file.Flush(flushToDisk: true);
        }
        File.Move(temp, FilePath, overwrite: true);
    }

    // A file that can't be read counts as empty: what its jobs left behind
    // is then listed as leftovers.
    private static TrackerFile Read()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<TrackerFile>(File.ReadAllText(FilePath), JsonOptions) ?? new()
                : new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }
}
