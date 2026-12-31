// ============================================================
// ManagedFiles.cs
// ------------------------------------------------------------
// The files behind the Manage Files window (Andy, 2026-12-30): what each
// stage's folder holds, and restoring and deleting it. No window code
// here; all of it runs off the UI thread.
//
// A stage has a folder of files still to be worked on and one of files
// that are done, and an item's status is which of the two it is in:
//
//   Stage        To do                  Done
//   ISOs         <Backup>\ISO           <Backup>\Completed
//   Rips         <folder>               <folder>\Completed
//   Remuxes      <folder>               <folder>\Completed
//   Transcodes   <folder>               <folder>\Transferred
//
// So nothing depends on an earlier stage still being on disk. Transcodes'
// two folders are the last two tabs: Transferred is the folder transcodes
// are moved into by hand once they are copied to Plex.
// ============================================================

using System.ComponentModel;
using System.IO;

namespace TranscodeTools;

public enum FileStage { Isos, Rips, Remuxes, Transcodes, Transferred }

// One line in the window: a disc's backup, a movie folder, a season, or a
// show's files that are in no season (OwnFilesOnly).
public sealed class ManagedItem : INotifyPropertyChanged
{
    public required string Title  { get; init; }
    public required string Path   { get; init; }
    public required string Status { get; init; }
    public required long   Bytes  { get; init; }

    // The stage's folder this is in: its Path is under it.
    public required string Root { get; init; }

    // In the stage's done folder, or a disc marked complete.
    public required bool Done { get; init; }

    // In the stage's done folder, so it can go back.
    public bool CanRestore   { get; init; }
    public bool OwnFilesOnly { get; init; }

    // Being read, ripped or played, so left alone.
    public bool InUse   { get; init; }
    public bool CanTick => !InUse;

    public string Size => ManagedFiles.SizeText(Bytes);

    private bool _ticked;
    public bool Ticked
    {
        get => _ticked;
        set
        {
            if (_ticked == value) return;
            _ticked = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Ticked)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public static class ManagedFiles
{
    public const string TransferredFolderName = "Transferred";

    private static readonly EnumerationOptions AllFiles = new() { RecurseSubdirectories = true, AttributesToSkip = 0 };

    // The words for a stage's done and to-do items.
    private static (string Done, string ToDo) Words(FileStage stage) => stage switch
    {
        FileStage.Isos    => ("Ripped", "Not ripped yet"),
        FileStage.Rips    => ("Remuxed", "Not remuxed yet"),
        FileStage.Remuxes => ("Transcoded", "Not transcoded yet"),
        _                 => ("Transferred", "Not transferred yet"),
    };

    // ── Listing ──────────────────────────────────────────────────────

    // What the stage holds under `folder`. discInUse: whether Rip mode is
    // using the disc.
    public static List<ManagedItem> List(FileStage stage, string folder, Func<string, bool> discInUse)
    {
        var completed   = Path.Combine(folder, DiscStore.CompletedFolderName);
        var transferred = Path.Combine(folder, TransferredFolderName);
        var items = stage switch
        {
            FileStage.Isos        => Discs(folder, discInUse),
            FileStage.Transcodes  => Folders(stage, folder, done: false),
            FileStage.Transferred => Folders(stage, transferred, done: true),
            _                     => Folders(stage, folder, done: false).Concat(Folders(stage, completed, done: true)),
        };
        return items.OrderBy(i => i.Title, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static IEnumerable<ManagedItem> Discs(string backupFolder, Func<string, bool> discInUse)
    {
        var records   = DiscStore.LoadAll(backupFolder, []).DistinctBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                                 .ToDictionary(d => d.Name, StringComparer.OrdinalIgnoreCase);
        var completed = Path.Combine(backupFolder, DiscStore.CompletedFolderName);

        foreach (var root in new[] { DiscStore.IsoFolder(backupFolder), completed }.Where(Directory.Exists))
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(root, "*" + DiscStore.BackupExtension))
            {
                var name     = Path.GetFileNameWithoutExtension(path);
                var record   = records.GetValueOrDefault(name);
                var finished = root == completed;
                var done     = finished || record?.Complete == true;
                var inUse    = !finished && discInUse(name);
                yield return new ManagedItem
                {
                    Title      = DiscTitle(name, record),
                    Path       = path,
                    Root       = root,
                    Bytes      = DiscStore.BackupBytes(path),
                    Done       = done,
                    CanRestore = finished,
                    InUse      = inUse,
                    Status     = inUse ? "In use" : done ? Words(FileStage.Isos).Done : Words(FileStage.Isos).ToDo,
                };
            }
        }
    }

    // The disc's name, and the movie or show it was matched to.
    private static string DiscTitle(string name, DiscRecord? record)
    {
        if (record?.Match is not { } match) return name;
        var season = record.Season is { } number ? $" - Season {number:00}" : "";
        return $"{name} - {match.Title}{(match.Year.Length > 0 ? $" ({match.Year})" : "")}{season}";
    }

    // Movies and seasons, told apart as the main window does: a folder with
    // subfolders is a show.
    private static IEnumerable<ManagedItem> Folders(FileStage stage, string root, bool done)
    {
        if (!Directory.Exists(root)) yield break;

        // With moves to Completed\ turned off, a file still in its folder may
        // have been run.
        var status = done ? Words(stage).Done
                   : stage != FileStage.Transcodes && AppSettings.Instance.DisableMoveCompleted ? "Not known"
                   : Words(stage).ToDo;

        foreach (var path in Directory.EnumerateDirectories(root))
        {
            var name = Path.GetFileName(path);
            if (ExcludedFolders.Contains(name) ||
                name.Equals(TransferredFolderName, StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith(DiscStore.BackupExtension, StringComparison.OrdinalIgnoreCase)) continue;

            var title   = FileListing.PlexTags.Replace(name, "").Trim();
            var seasons = Directory.GetDirectories(path);
            if (seasons.Length == 0)
            {
                yield return Item(title, path, ownFilesOnly: false);
                continue;
            }
            foreach (var season in seasons)
                yield return Item($"{title} - {Path.GetFileName(season)}", season, ownFilesOnly: false);
            if (ShowFolder.HasOwnFiles(path))
                yield return Item($"{title} - {ShowFolder.OwnFilesLabel}", path, ownFilesOnly: true);
        }

        ManagedItem Item(string title, string path, bool ownFilesOnly) => new()
        {
            Title        = title,
            Path         = path,
            Root         = root,
            Bytes        = FilesIn(path, ownFilesOnly).Sum(f => f.Length),
            Done         = done,
            CanRestore   = done,
            OwnFilesOnly = ownFilesOnly,
            Status       = status,
        };
    }

    private static IEnumerable<FileInfo> FilesIn(string path, bool ownFilesOnly) =>
        ownFilesOnly
            ? new DirectoryInfo(path).EnumerateFiles()
            : new DirectoryInfo(path).EnumerateFiles("*", AllFiles);

    public static string SizeText(long bytes) =>
        bytes >= 1L << 30 ? $"{bytes / (double)(1L << 30):N1} GB" : $"{bytes / (double)(1L << 20):N0} MB";

    // ── Restoring and deleting ───────────────────────────────────────
    // Both throw IOException or UnauthorizedAccessException when Windows
    // refuses a file.

    // Deletes the item for good.
    public static void Delete(ManagedItem item)
    {
        if (item.OwnFilesOnly)
            foreach (var file in FilesIn(item.Path, ownFilesOnly: true)) file.Delete();
        else
            DiscStore.DeleteBackup(item.Path);   // a file or a folder
        RemoveEmptyParents(item);
    }

    // Moves the item from the stage's done folder back to its to-do one.
    // Never overwrites: throws, moving nothing, when a file of the same name
    // is there already.
    public static void Restore(FileStage stage, string folder, ManagedItem item)
    {
        if (stage == FileStage.Isos)
        {
            DiscStore.MoveBackup(item.Path, Path.Combine(DiscStore.IsoFolder(folder), Path.GetFileName(item.Path)));
            return;
        }

        var moves = FilesIn(item.Path, item.OwnFilesOnly)
            .Select(f => (From: f.FullName, To: Path.Combine(folder, Path.GetRelativePath(item.Root, f.FullName))))
            .ToList();
        if (moves.FirstOrDefault(m => File.Exists(m.To)) is { To: { } taken })
            throw new IOException($"{taken} already exists.");

        foreach (var (from, to) in moves)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Move(from, to);
        }
        if (!item.OwnFilesOnly) Directory.Delete(item.Path, recursive: true);   // only empty folders are left
        RemoveEmptyParents(item);
    }

    // A show's folder goes with its last season.
    private static void RemoveEmptyParents(ManagedItem item)
    {
        var folder = item.OwnFilesOnly ? item.Path : Path.GetDirectoryName(item.Path)!;
        while (folder.Length > item.Root.Length && !Directory.EnumerateFileSystemEntries(folder).Any())
        {
            Directory.Delete(folder);
            folder = Path.GetDirectoryName(folder)!;
        }
    }
}
