// ============================================================
// MakeMkvRip.cs
// ------------------------------------------------------------
// The rip behind Rip mode's Rip Disc: every named title not yet ripped.
// The backup is opened once in MakeMKV and its titles saved one after
// another (MakeMkvSession; plan item 11, Andy 2026-12-15). When that can't
// be done (a MakeMKV that won't take the connection), the log says so and
// each title gets a run of its own,
// `makemkvcon -r --noscan --minlength=0 mkv <source> <title> <folder>`,
// which opens the backup again every time. The same goes for the titles
// left when the session's MakeMKV ends part way. Logged to the disc's
// rip.log (<Backup>\Logs\<DISC>\, RipLog), one session per Rip Disc.
//
// The source is the backup, as the info run reads it: `iso:<file>` for
// a DVD's image, `file:<folder>` for a Blu-ray's BDMV folder. The title
// is MakeMKV's own number for it (TitleRecord.MakeMkvTitle), which only
// holds with the info run's --minlength (MakeMkvInfo.MinLength), since
// MakeMKV numbers its titles after that filter.
//
// MakeMKV picks the file name itself and has no option to change it
// (measured 2026-11-18, 1.18.3), and a successful run names no file in
// its output (measured 2026-08-14). So each title rips into a folder of
// its own, <Output>\Ripping\<DISC>\t<N>\ (StagingFolder), emptied for
// it: the one .mkv that appears there is that title's, whatever another
// disc is ripping at the same time (Andy, 2026-11-27: each disc runs its
// own loop). The file is renamed
// to the title's Plex name and moved into its folder,
// <Output>\<movie>\<name>.mkv, or for a TV disc
// <Output>\<show>\Season NN\<name>.mkv (TitleNaming.TargetFolder), on the same
// drive, so the move is instant, and the title's folder is deleted. An
// existing file there was confirmed for overwriting before the rip
// started. Ripping\ is in the global exclusion list (ExcludedFolders),
// so Remux never lists it.
//
// A disc's titles rip one at a time, in title order (Andy, 2026-12-01:
// ripping them side by side was measured and is not wanted). How many
// discs rip at once is RipQueue's, set in Preferences.
//
// A title is rejected, and its reason kept on the title (RipError) and
// logged, when: MakeMKV has no number for it; it failed the info run's
// check (chapters, or runtime for a Blu-ray title built from a clip);
// its folder can't be made ready; MakeMKV can't be started, exits with an
// error or says it did not save it; anything other than exactly one file
// is left; or the file's size is out of range for the title's size on the
// disc (TINFO field 11). The range is 0.95-1.00 on a DVD (measured
// 0.978-0.981) and 0.85-1.10 on a Blu-ray (measured 0.914-1.068 on 26
// titles of five discs; Andy, 2026-12-15, to be adjusted if a good rip
// falls outside it). A Blu-ray title under a minute is only logged: those
// measured anywhere from 0.05 to 0.86. A
// rejected title's folder is deleted with whatever is in it, so nothing
// half-made is left looking finished, and the other titles go ahead.
//
// Cancel kills the running MakeMKV, deletes its title's folder and stops;
// the titles already ripped keep their files. No disk-space check: the
// user is responsible for space (Andy, 2026-11-19).
//
// Progress: the title ripping, of the total, and MakeMKV's bar for it
// once it is saving. "opening" shows while the backup is opened: once for
// the disc, or for every title when each has a run of its own. Such a run
// first reopens the whole backup ("Opening DVD/Blu-ray disc") with a bar
// of its own that runs 0-100 quickly, then saves the title ("Saving all
// titles to MKV files", PRGT code 5024 on DVD and Blu-ray alike, measured
// on 82 rips). Only the saving bar is shown; until then, the row reads
// "opening" with no percentage (Andy, 2026-11-28: a short wait beats a
// percentage that runs twice; G-T10).
// ============================================================

using System.Diagnostics;
using System.IO;

namespace TranscodeTools;

// `Index` is the title ripping, of `Count`, and `Fraction` MakeMKV's bar
// for its saving, 0..1; null until it has started saving.
public sealed record RipProgress(int Index, int Count, double? Fraction);

// A title to rip and the file it becomes.
public sealed record RipItem(TitleRecord Title, string Target);

public static class MakeMkvRip
{
    public const string StagingFolderName = "Ripping";

    // MakeMKV's PRGT line for the saving job, the part of a run that is
    // the rip itself.
    private const string SavingTask = "PRGT:5024,";

    // The ripped file's size against the title's on the disc.
    private static readonly (double Low, double High) DvdSizeRange    = (0.95, 1.00);
    private static readonly (double Low, double High) BluRaySizeRange = (0.85, 1.10);

    // A Blu-ray title shorter than this has no size range.
    private const int BluRaySizeCheckSeconds = 60;

    // The disc's own folder under Ripping\; each title rips into t<N>\ in it.
    public static string StagingFolder(string outputFolder, string discName) =>
        Path.Combine(outputFolder, StagingFolderName, discName);

    // Rips the items one at a time, in order. `titleDone` is called after
    // every title, ripped or rejected, to save the record. Throws
    // OperationCanceledException on cancel, and IOException /
    // UnauthorizedAccessException if `titleDone` can't save. The log is
    // the caller's RipLog session (the disc's rip.log, group M).
    public static async Task RunAsync(
        string makeMkvPath,
        DiscRecord disc,
        string backupPath,
        string outputFolder,
        TextWriter log,
        IReadOnlyList<RipItem> items,
        IProgress<RipProgress> progress,
        Action<TitleRecord> titleDone,
        CancellationToken token)
    {
        log.WriteLine($"Disc:    {disc.Name}");
        log.WriteLine($"Backup:  {backupPath}");
        log.WriteLine($"Output:  {outputFolder}");
        log.WriteLine($"Titles:  {string.Join(", ", items.Select(i => i.Title.Number))}");
        log.WriteLine(new string('-', 60));

        var source     = disc.BluRay ? $"file:{backupPath}" : $"iso:{backupPath}";
        var discFolder = StagingFolder(outputFolder, disc.Name);
        int ripped     = 0;

        MakeMkvSession? session = null;
        try
        {
            progress.Report(new RipProgress(1, items.Count, null));
            session = OpenSession(makeMkvPath, backupPath, log, token);

            for (int i = 0; i < items.Count; i++)
            {
                var (title, target) = items[i];
                var index = i + 1;
                progress.Report(new RipProgress(index, items.Count, session == null ? null : 0));

                log.WriteLine();
                log.WriteLine($"title {title.Number} -> {target}");
                title.FileName  = null;
                title.FileBytes = 0;
                title.RipError = await RipOneAsync(session, makeMkvPath, disc, title, source,
                    Path.Combine(discFolder, $"t{title.Number}"), target, log,
                    new Relay<double>(done => progress.Report(new RipProgress(index, items.Count, done))),
                    token);
                log.WriteLine(title.RipError == null
                    ? $"title {title.Number}: ripped, {title.FileBytes:N0} bytes"
                    : $"title {title.Number}: REJECTED: {title.RipError}");

                if (title.RipError == null) ripped++;
                titleDone(title);

                if (session is { HasEnded: true })
                {
                    log.WriteLine("MakeMKV's session has ended. " + OneRunPerTitle);
                    session.Dispose();
                    session = null;
                }
            }
        }
        catch (OperationCanceledException)
        {
            RemoveIfEmpty(discFolder, outputFolder, log);
            log.WriteLine();
            log.WriteLine($"Cancelled: {ripped} of {items.Count} ripped.");
            throw;
        }
        finally
        {
            session?.Dispose();
        }
        RemoveIfEmpty(discFolder, outputFolder, log);

        log.WriteLine();
        log.WriteLine($"Done: {ripped} of {items.Count} ripped.");

        var unnamed = TitleNaming.UnnamedListed(disc);
        log.WriteLine();
        log.WriteLine(unnamed.Count == 0
            ? "Every listed title is named."
            : $"Listed titles left unnamed ({unnamed.Count}):");
        foreach (var t in unnamed)
            log.WriteLine($"  title {t.Number}  {t.Duration,8}  {t.DiscPlaylist ?? t.Playlist ?? ""}");
    }

    private const string OneRunPerTitle = "Ripping with one MakeMKV run per title.";

    // The backup opened once for all its titles, or null, after logging
    // why, when MakeMKV won't do that.
    private static MakeMkvSession? OpenSession(
        string makeMkvPath, string backupPath, TextWriter log, CancellationToken token)
    {
        log.WriteLine($"> \"{makeMkvPath}\" guiserver: {backupPath}");
        var timer = Stopwatch.StartNew();
        try
        {
            var session = MakeMkvSession.Open(makeMkvPath, backupPath, MakeMkvInfo.MinLength, log, token);
            log.WriteLine($"{session.Version} opened the backup in {timer.Elapsed.TotalSeconds:0.0} s, {session.TitleCount} titles.");
            return session;
        }
        catch (MakeMkvException ex)
        {
            log.WriteLine($"MakeMKV could not open the backup once for every title: {ex.Message}");
            log.WriteLine(OneRunPerTitle);
            return null;
        }
    }

    // Rips one title through its own folder to `target`, in `session`, or
    // with a MakeMKV run of its own when there is none. Null when it
    // ripped; otherwise why not. MakeMKV's output goes to `log`, rip.log.
    // `saving` gets MakeMKV's bar for the saving, from 0 when it starts.
    private static async Task<string?> RipOneAsync(
        MakeMkvSession? session, string makeMkvPath, DiscRecord disc, TitleRecord title, string source,
        string folder, string target, TextWriter log, IProgress<double> saving, CancellationToken token)
    {
        if (title.MakeMkvTitle is not int makeMkvTitle)
            return "MakeMKV listed no title number for it";
        if (!title.Verified)
            return title.Note.Length > 0 ? $"it failed the info run's check: {title.Note}" : "it failed the info run's check";

        try
        {
            // A folder left by a crash is emptied, so only this rip's file can be in it.
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"its rip folder {folder} could not be made ready: {ex.Message}";
        }

        string? failure;
        try
        {
            failure = session != null
                ? session.SaveTitle(makeMkvTitle, folder, saving)
                : await RunForTitleAsync(makeMkvPath, source, makeMkvTitle, folder, log, saving, token);
        }
        catch (OperationCanceledException)
        {
            // The session's MakeMKV is gone already: cancelling ends it.
            DeleteFolder(folder, log);
            throw;
        }
        catch (MakeMkvException ex)
        {
            failure = ex.Message;
        }
        if (failure != null)
        {
            DeleteFolder(folder, log);
            return failure;
        }

        var created = Directory.GetFiles(folder, "*.mkv");
        if (created.Length != 1)
        {
            DeleteFolder(folder, log);
            return created.Length == 0
                ? "MakeMKV wrote no file"
                : $"MakeMKV wrote {created.Length} files, not one: {string.Join(", ", created.Select(Path.GetFileName))}";
        }

        var file  = created[0];
        var name  = Path.GetFileName(file);
        var bytes = new FileInfo(file).Length;
        if (title.SourceBytes > 0)
        {
            var ratio = (double)bytes / title.SourceBytes;
            log.WriteLine($"title {title.Number}: {name} is {ratio:0.000} of the disc title's {title.SourceBytes:N0} bytes");
            var range = disc.BluRay ? BluRaySizeRange : DvdSizeRange;
            var isChecked = !disc.BluRay || title.Seconds >= BluRaySizeCheckSeconds;
            if (isChecked && (ratio < range.Low || ratio > range.High))
            {
                DeleteFolder(folder, log);
                return $"{name} is {ratio:0.000} of the disc title's size, outside {range.Low:0.00}-{range.High:0.00}";
            }
        }
        else if (!disc.BluRay)
        {
            DeleteFolder(folder, log);
            return "MakeMKV gave no size for it, so its rip can't be checked";
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(file, target, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            DeleteFolder(folder, log);
            return $"{name} could not be moved to {target}: {ex.Message}";
        }

        DeleteFolder(folder, log);
        title.FileName  = target;
        title.FileBytes = bytes;
        return null;
    }

    // One title by a makemkvcon run of its own. Null when it exited
    // cleanly; otherwise why not.
    private static async Task<string?> RunForTitleAsync(
        string makeMkvPath, string source, int makeMkvTitle, string folder,
        TextWriter log, IProgress<double> saving, CancellationToken token)
    {
        var args = new[]
        {
            "-r", "--noscan", $"--minlength={MakeMkvInfo.MinLength}", "--progress=-same",
            "mkv", source, makeMkvTitle.ToString(), folder,
        };

        // Set once MakeMKV moves on from reopening the backup to saving;
        // read on the threads reading its output.
        int started = 0;
        var result = await MakeMkv.RunAsync(makeMkvPath, args, log,
            new Relay<MakeMkvProgress>(p =>
            {
                if (Volatile.Read(ref started) == 1) saving.Report(p.Total);
            }),
            token,
            onLine: line =>
            {
                if (!line.StartsWith(SavingTask, StringComparison.Ordinal)) return;
                Volatile.Write(ref started, 1);
                saving.Report(0);
            });
        return result.ExitCode == 0 ? null : MakeMkv.ExitFailure(result).Message;
    }

    // Deletes a title's folder with whatever is in it: a half-made or
    // rejected rip left there would look like a finished one.
    private static void DeleteFolder(string folder, TextWriter log)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.WriteLine($"could not be deleted: {folder}: {ex.Message}");
        }
    }

    // Removes the disc's folder under Ripping\, and Ripping\ itself, once
    // nothing is left in them. Another disc ripping keeps Ripping\ in use.
    private static void RemoveIfEmpty(string discFolder, string outputFolder, TextWriter log)
    {
        foreach (var folder in new[] { discFolder, Path.Combine(outputFolder, StagingFolderName) })
        {
            try
            {
                if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
                    Directory.Delete(folder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.WriteLine($"could not be removed: {folder}: {ex.Message}");
            }
        }
    }

    // Passes each report straight on, on the reporting thread. The caller's
    // own IProgress takes it to the UI thread.
    private sealed class Relay<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
