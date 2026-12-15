// ============================================================
// DiscStore.cs
// ------------------------------------------------------------
// Rip mode's folder layout under its Backup folder, and saving and
// loading the disc records kept in it. The layout follows Remux and
// Transcode: the source media in its own folder, the mode's
// per-title files under a folder named for the mode, finished
// sources moved to Completed\, and logs by disc.
//
//   <Backup>\
//       ISO\<DISC>.iso                    MakeMKV's backup: an image file
//                                         for a DVD, a BDMV folder for a
//                                         Blu-ray (see Backup*)
//       Rip\<DISC>\disc.json              the disc record
//       Rip\<DISC>\<DISC>.reserve         space held while the disc's
//                                         backup runs (DiskSpace), hidden
//       Completed\<DISC>.iso              a complete disc's backup
//       Logs\<DISC>\                      the disc's logs, one file per
//                                         kind (RipLog)
//
// The ISO and Rip folders are skipped by Remux's folder scan
// (ExcludedFolders), so a Remux pointed at the same folder never
// lists them as titles.
//
// JSON via System.Text.Json, the same way AppSettings is saved.
// ============================================================

using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace TranscodeTools;

public static class DiscStore
{
    public const string IsoFolderName       = "ISO";
    public const string RipFolderName       = "Rip";
    public const string CompletedFolderName = "Completed";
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

    // ── Names ────────────────────────────────────────────────────────

    // The device names Windows keeps for itself, with any extension.
    private static readonly string[] ReservedNames =
        new[] { "CON", "PRN", "AUX", "NUL" }
            .Concat(Enumerable.Range(1, 9).SelectMany(n => new[] { $"COM{n}", $"LPT{n}" }))
            .ToArray();

    // The name as the disc's folders would carry it: Windows drops spaces
    // and dots from a folder name's end.
    public static string CleanName(string name) => name.Trim().TrimEnd('.', ' ');

    // Why a disc can't be given this name, which names its ISO, its folder
    // under Rip\ and its logs; null when it can.
    public static string? NameProblem(string name)
    {
        if (name.Length == 0) return "Type a name.";

        var bad = name.Where(Path.GetInvalidFileNameChars().Contains).Distinct().ToList();
        if (bad.Count > 0)
            return $"A name can't contain {string.Join(" ", bad)}";

        return ReservedNames.Contains(name.Split('.')[0].TrimEnd(), StringComparer.OrdinalIgnoreCase)
            ? $"{name} is a name Windows keeps for itself."
            : null;
    }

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

    // Whether a backup under this name is running: its reserve file is in
    // Rip\<DISC>\ from the moment the backup starts until it ends
    // (SpaceReservation), where the ISO takes about half a minute to appear.
    // The folder alone says nothing, since a cancelled backup leaves it.
    public static bool BackupRunning(string backupFolder, string discName) =>
        File.Exists(DiskSpace.ReservePath(backupFolder, discName));

    // Whether the disc has been processed before, judged from what is on
    // disk rather than from the logs, so it holds with Write Log Files off
    // (Andy, 2026-12-04): its backup in Completed\, or its record in
    // Rip\<DISC>\. The record stays after Complete, so a disc whose
    // completed ISO was deleted is still asked about; once both are gone it
    // isn't. A backup that failed part way leaves no record, so it doesn't
    // count. A backup still in ISO\ is asked about separately ("already
    // exists").
    public static bool ProcessedBefore(string backupFolder, string discName) =>
        BackupExists(CompletedPath(backupFolder, discName)) ||
        File.Exists(Path.Combine(DiscFolder(backupFolder, discName), RecordFileName));

    private static DiscRecord? Read(string discFolder)
    {
        var path = Path.Combine(discFolder, RecordFileName);
        if (!File.Exists(path)) return null;

        if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject record)
            throw new JsonException($"{RecordFileName} is empty");
        Convert(record);
        return record.Deserialize<DiscRecord>(JsonOptions)
               ?? throw new JsonException($"{RecordFileName} is empty");
    }

    // Brings a record saved with an older schema to the current shape, in
    // memory, before it is read; the file itself changes at the next Save.
    // Schema 1 held the match as "Tmdb", on the disc and on a Multiple Titles
    // disc's main titles, and only TMDB was searched then: it becomes
    // "Match", marked as TMDB (Andy, 2026-12-08: converted, not dropped).
    private static void Convert(JsonObject record)
    {
        var schema = record["SchemaVersion"]?.GetValue<int>() ?? 1;
        if (schema >= DiscRecord.CurrentSchema) return;

        MoveTmdbMatch(record);
        if (record["Titles"] is JsonArray titles)
            foreach (var title in titles.OfType<JsonObject>())
                MoveTmdbMatch(title);
        record["SchemaVersion"] = DiscRecord.CurrentSchema;
    }

    private static void MoveTmdbMatch(JsonObject owner)
    {
        if (!owner.TryGetPropertyValue("Tmdb", out var match)) return;
        owner.Remove("Tmdb");
        if (match is JsonObject found)
        {
            found["Source"] = nameof(MatchSource.Tmdb);
            owner["Match"]  = found;
        }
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
