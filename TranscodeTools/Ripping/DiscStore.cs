// ============================================================
// DiscStore.cs
// ------------------------------------------------------------
// Rip mode's folder layout under its Backup folder, and saving and
// loading the disc records kept in it. The layout follows Remux and
// Transcode: the source media in its own folder, the mode's
// per-title files under a folder named for the mode, finished
// sources moved to Completed\, and logs by run.
//
//   <Backup>\
//       ISO\<DISC>.iso                    MakeMKV's backup: an image file
//                                         for a DVD, a BDMV folder for a
//                                         Blu-ray (see Backup*)
//       Rip\<DISC>\disc.json              the disc record
//       Rip\<DISC>\<DISC>.reserve         space held while the disc's
//                                         backup runs (DiskSpace), hidden
//       Completed\<DISC>.iso              a complete disc's backup
//       Logs\<timestamp>\<DISC>\          backup/info/naming/player logs
//
// The ISO and Rip folders are skipped by Remux's folder scan
// (ExcludedFolders), so a Remux pointed at the same folder never
// lists them as titles.
//
// JSON via System.Text.Json, the same way AppSettings is saved.
// ============================================================

using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TranscodeTools;

public static class DiscStore
{
    public const string IsoFolderName       = "ISO";
    public const string RipFolderName       = "Rip";
    public const string CompletedFolderName = "Completed";
    public const string LogsFolderName      = "Logs";
    public const string RecordFileName      = "disc.json";
    public const string BackupExtension     = ".iso";

    // Enums are saved by name ("Tv"), so disc.json reads plainly.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters    = { new JsonStringEnumConverter() },
    };

    // ── Paths ────────────────────────────────────────────────────────

    public static string IsoFolder(string backupFolder) =>
        Path.Combine(backupFolder, IsoFolderName);

    public static string IsoPath(string backupFolder, string discName) =>
        Path.Combine(IsoFolder(backupFolder), discName + BackupExtension);

    // Where Complete moves the backup, beside Remux's own Completed\ entries.
    public static string CompletedPath(string backupFolder, string discName) =>
        Path.Combine(backupFolder, CompletedFolderName, discName + BackupExtension);

    public static string RipRoot(string backupFolder) =>
        Path.Combine(backupFolder, RipFolderName);

    // The disc's own folder: its record, and its reserve file while a
    // backup runs.
    public static string DiscFolder(string backupFolder, string discName) =>
        Path.Combine(RipRoot(backupFolder), discName);

    // One folder per run, one log per stage: Logs\<timestamp>\<DISC>\backup.log
    // and so on, the same form the Remux/Transcode logs use. The timestamp
    // is the run's start, so one run's stages share a folder.
    public static string RunLogFolder(string backupFolder, DateTime runStarted, string discName) =>
        Path.Combine(backupFolder, LogsFolderName, runStarted.ToString("yyyyMMdd_HHmmss"), discName);

    // ── The backup ───────────────────────────────────────────────────
    // MakeMKV writes a DVD backup as an image file and a Blu-ray backup
    // as a BDMV folder, both at IsoPath. Everything that checks, sizes,
    // moves or deletes a backup goes through these, so both kinds are
    // handled the same way.

    public static bool BackupExists(string backupPath) =>
        File.Exists(backupPath) || Directory.Exists(backupPath);

    // The image's length, or every file in the folder added up. 0 when
    // there is no backup.
    public static long BackupBytes(string backupPath) =>
        File.Exists(backupPath)        ? new FileInfo(backupPath).Length
        : Directory.Exists(backupPath) ? new DirectoryInfo(backupPath)
                                             .EnumerateFiles("*", SearchOption.AllDirectories)
                                             .Sum(f => f.Length)
        :                                0;

    // Deletes the image, or the folder with everything in it. Nothing
    // there is not an error.
    public static void DeleteBackup(string backupPath)
    {
        if (File.Exists(backupPath))
            File.Delete(backupPath);
        else if (Directory.Exists(backupPath))
            Directory.Delete(backupPath, recursive: true);
    }

    // Moves the image or folder to `target`, creating its parent folder.
    // Throws IOException when something is already at `target`: a backup
    // is never overwritten by a move.
    public static void MoveBackup(string backupPath, string target)
    {
        if (BackupExists(target))
            throw new IOException($"{target} already exists.");

        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        if (File.Exists(backupPath))
            File.Move(backupPath, target);
        else
            Directory.Move(backupPath, target);
    }

    // The disc names of every backup in ISO\: image files and BDMV folders
    // named <DISC>.iso.
    public static List<string> BackupNames(string backupFolder)
    {
        var folder = IsoFolder(backupFolder);
        if (!Directory.Exists(folder)) return new List<string>();

        return Directory.EnumerateFileSystemEntries(folder, "*" + BackupExtension)
                        .Select(Path.GetFileNameWithoutExtension)
                        .OfType<string>()
                        .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                        .ToList();
    }

    // ── Records ──────────────────────────────────────────────────────

    // Reads every disc record under <Backup>\Rip\, sorted by name. A disc
    // folder with no disc.json is not a problem; it is skipped. A record
    // that can't be read is not skipped silently: its folder and the
    // reason go into `problems` so the caller can show them.
    public static List<DiscRecord> LoadAll(string backupFolder, List<string> problems)
    {
        var discs = new List<DiscRecord>();
        var root  = RipRoot(backupFolder);
        if (!Directory.Exists(root)) return discs;

        foreach (var folder in Directory.GetDirectories(root).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (Read(folder) is { } disc)
                    discs.Add(disc);
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                problems.Add($"{Path.GetFileName(folder)}: {ex.Message}");
            }
        }
        return discs;
    }

    // Whether a backup of the disc has run before: a backup.log in any of
    // its run log folders, Logs\<timestamp>\<DISC>\. This, not the record,
    // is what Backup asks about (Andy, 2026-11-27): it survives the ISO
    // moving to Completed\, and once the logs are purged the disc is not
    // questioned.
    public static bool HasBackupLog(string backupFolder, string discName)
    {
        var logs = Path.Combine(backupFolder, LogsFolderName);
        return Directory.Exists(logs) &&
               Directory.EnumerateDirectories(logs)
                        .Any(run => File.Exists(Path.Combine(run, discName, BackupJob.LogFileName)));
    }

    private static DiscRecord? Read(string discFolder)
    {
        var path = Path.Combine(discFolder, RecordFileName);
        if (!File.Exists(path)) return null;

        return JsonSerializer.Deserialize<DiscRecord>(File.ReadAllText(path), JsonOptions)
               ?? throw new JsonException($"{RecordFileName} is empty");
    }

    // Deletes a disc's record, for a disc being backed up again: a new
    // backup means everything after it is redone. Only disc.json goes.
    public static void DeleteRecord(string backupFolder, string discName)
    {
        var path = Path.Combine(DiscFolder(backupFolder, discName), RecordFileName);
        if (File.Exists(path)) File.Delete(path);
    }

    // Writes the record to a temporary file first, then swaps it into
    // place, so a crash mid-write never leaves a half-written disc.json.
    public static void Save(string backupFolder, DiscRecord disc)
    {
        var folder = DiscFolder(backupFolder, disc.Name);
        Directory.CreateDirectory(folder);

        var path = Path.Combine(folder, RecordFileName);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(disc, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }
}
