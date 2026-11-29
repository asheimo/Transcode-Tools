// ============================================================
// MakeMkvRip.cs
// ------------------------------------------------------------
// The rip behind Rip mode's Complete: every named title not yet ripped,
// one `makemkvcon -r --noscan --minlength=0 mkv <source> <title> <folder>`
// run each. Logged to rip.log beside the disc's other logs (naming.log,
// info.log), appended on every Complete.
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
// it: the one .mkv that appears there is that title's, whatever else is
// ripping at the same time (Andy, 2026-11-27: each disc runs its own
// loop, and a disc can run several rips at once). The file is renamed
// to the title's Plex name and moved into its folder,
// <Output>\<movie>\<name>.mkv, or for a TV disc
// <Output>\<show>\Season NN\<name>.mkv (TitleNaming.TargetFolder), on the same
// drive, so the move is instant, and the title's folder is deleted. An
// existing file there was confirmed for overwriting before the rip
// started. Ripping\ is in the global exclusion list (ExcludedFolders),
// so Remux never lists it.
//
// Titles rip `ripsAtOnce` at a time (Preferences, starting at 1). Each
// title's MakeMKV output and RipMonitor summary go to rip.log as one
// block when the title ends, so titles ripping side by side don't
// interleave there.
//
// A title is rejected, and its reason kept on the title (RipError) and
// logged, when: MakeMKV has no number for it; it failed the info run's
// check (chapters, or runtime for a Blu-ray title built from a clip);
// its folder can't be made ready; MakeMKV can't be started or exits
// with an error; the run leaves anything other than exactly one file;
// or, on a DVD, the file is outside 0.95-1.00 of the title's size on
// the disc (TINFO field 11; measured 0.978-0.981 on DVD rips). A
// Blu-ray's ratio is only logged until real rips give a range. A
// rejected title's folder is deleted with whatever is in it, so nothing
// half-made is left looking finished, and the other titles go ahead.
//
// Cancel kills every running MakeMKV, deletes their folders and stops;
// the titles already ripped keep their files. No disk-space check: the
// user is responsible for space (Andy, 2026-11-19).
//
// Progress: titles started of the total, and the average of MakeMKV's
// bar for the titles saving. Each run first reopens the whole backup
// ("Opening DVD/Blu-ray disc") with a bar of its own that runs 0-100
// quickly, then saves the title ("Saving all titles to MKV files", PRGT
// code 5024 on DVD and Blu-ray alike, measured on 82 rips). Only the
// saving bar is shown; until a running title is saving, the row reads
// "opening" with no percentage (Andy, 2026-11-28: a short wait beats a
// percentage that runs twice; G-T10).
//
// While each title rips, RipMonitor samples the drives and MakeMKV's
// CPU: a summary per title in rip.log and every sample in rip_perf.csv
// beside it, to show whether ripping titles side by side helps.
// ============================================================

using System.IO;
using System.Text;

namespace TranscodeTools;

// `Index` titles started of `Count`, and MakeMKV's bar for the titles
// saving, averaged, 0..1; null while no running title has started saving.
public sealed record RipProgress(int Index, int Count, double? Fraction);

// A title to rip and the file it becomes.
public sealed record RipItem(TitleRecord Title, string Target);

public static class MakeMkvRip
{
    public const string LogFileName       = "rip.log";
    public const string StagingFolderName = "Ripping";

    // MakeMKV's PRGT line for the saving job, the part of a run that is
    // the rip itself.
    private const string SavingTask = "PRGT:5024,";

    private const double SizeBandLow  = 0.95;
    private const double SizeBandHigh = 1.00;

    // The disc's own folder under Ripping\; each title rips into t<N>\ in it.
    public static string StagingFolder(string outputFolder, string discName) =>
        Path.Combine(outputFolder, StagingFolderName, discName);

    // Rips the items, `ripsAtOnce` at a time. `titleDone` is called after
    // every title, ripped or rejected, one call at a time, to save the
    // record. Throws OperationCanceledException on cancel, and
    // IOException / UnauthorizedAccessException if rip.log can't be
    // written or `titleDone` can't save.
    public static async Task RunAsync(
        string makeMkvPath,
        DiscRecord disc,
        string backupPath,
        string outputFolder,
        string logPath,
        IReadOnlyList<RipItem> items,
        int ripsAtOnce,
        IProgress<RipProgress> progress,
        Action<TitleRecord> titleDone,
        CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        await using var log = new StreamWriter(logPath, append: true, Encoding.UTF8) { AutoFlush = true };
        log.WriteLine(new string('=', 60));
        log.WriteLine("TranscodeTools Rip Log");
        log.WriteLine($"Run:     {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        log.WriteLine($"Disc:    {disc.Name}");
        log.WriteLine($"Backup:  {backupPath}");
        log.WriteLine($"Output:  {outputFolder}");
        log.WriteLine($"Titles:  {string.Join(", ", items.Select(i => i.Title.Number))}");
        log.WriteLine($"At once: {ripsAtOnce}");
        log.WriteLine(new string('-', 60));

        var source     = disc.BluRay ? $"file:{backupPath}" : $"iso:{backupPath}";
        var csvPath    = Path.Combine(Path.GetDirectoryName(logPath)!, RipMonitor.CsvFileName);
        var discFolder = StagingFolder(outputFolder, disc.Name);

        // Guards rip.log, rip_perf.csv, titleDone and the progress counts,
        // which the titles ripping side by side share.
        var gate      = new object();
        var fractions = new double[items.Count];
        var saving    = new bool[items.Count];
        var running   = new HashSet<int>();
        int started   = 0;
        int ripped    = 0;

        void Report()
        {
            lock (gate)
            {
                var savingNow = running.Where(r => saving[r]).ToList();
                progress.Report(new RipProgress(started, items.Count,
                    savingNow.Count == 0 ? null : savingNow.Average(r => fractions[r])));
            }
        }

        using var slots = new SemaphoreSlim(Math.Max(1, ripsAtOnce));

        async Task RipTitleAsync(int i)
        {
            await slots.WaitAsync(token);
            try
            {
                var (title, target) = items[i];
                lock (gate)
                {
                    started++;
                    running.Add(i);
                }
                Report();

                var block = new StringWriter();
                block.WriteLine();
                block.WriteLine($"title {title.Number} -> {target}");
                title.FileName  = null;
                title.FileBytes = 0;
                try
                {
                    title.RipError = await RipOneAsync(makeMkvPath, disc, title, source, backupPath, outputFolder,
                        Path.Combine(discFolder, $"t{title.Number}"), target, block, csvPath, gate,
                        new Relay<MakeMkvProgress>(p =>
                        {
                            lock (gate) fractions[i] = p.Total;
                            Report();
                        }),
                        () =>
                        {
                            lock (gate)
                            {
                                saving[i]    = true;
                                fractions[i] = 0;
                            }
                            Report();
                        },
                        token);
                    block.WriteLine(title.RipError == null
                        ? $"title {title.Number}: ripped, {title.FileBytes:N0} bytes"
                        : $"title {title.Number}: REJECTED: {title.RipError}");
                }
                finally
                {
                    lock (gate)
                    {
                        running.Remove(i);
                        saving[i] = false;
                        log.Write(block.ToString());
                    }
                }

                lock (gate)
                {
                    if (title.RipError == null) ripped++;
                    titleDone(title);
                }
            }
            finally
            {
                slots.Release();
            }
        }

        try
        {
            await Task.WhenAll(Enumerable.Range(0, items.Count).Select(i => RipTitleAsync(i)));
        }
        catch (OperationCanceledException)
        {
            RemoveIfEmpty(discFolder, outputFolder, log);
            log.WriteLine();
            log.WriteLine($"Cancelled: {ripped} of {items.Count} ripped.");
            throw;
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

    // Rips one title through its own folder to `target`. Null when it
    // ripped; otherwise why not. `log` is the title's own block.
    // `savingStarted` is called when MakeMKV moves on from reopening the
    // backup to saving the title.
    private static async Task<string?> RipOneAsync(
        string makeMkvPath, DiscRecord disc, TitleRecord title, string source, string backupPath,
        string outputFolder, string folder, string target, TextWriter log, string csvPath, object gate,
        IProgress<MakeMkvProgress> bars, Action savingStarted, CancellationToken token)
    {
        if (title.MakeMkvTitle is not int makeMkvTitle)
            return "MakeMKV listed no title number for it";
        if (!title.Verified)
            return title.Note.Length > 0 ? $"it failed the info run's check: {title.Note}" : "it failed the info run's check";

        try
        {
            // A folder left by a crash is emptied, so only this run's file can be in it.
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"its rip folder {folder} could not be made ready: {ex.Message}";
        }

        var args = new[]
        {
            "-r", "--noscan", $"--minlength={MakeMkvInfo.MinLength}", "--progress=-same",
            "mkv", source, makeMkvTitle.ToString(), folder,
        };

        var monitor = new RipMonitor(backupPath, outputFolder);
        MakeMkvResult result;
        monitor.Start();
        try
        {
            result = await MakeMkv.RunAsync(makeMkvPath, args, log, bars, token,
                onLine: line => { if (line.StartsWith(SavingTask, StringComparison.Ordinal)) savingStarted(); },
                onStarted: monitor.Attach);
        }
        catch (OperationCanceledException)
        {
            await monitor.StopAsync();
            DeleteFolder(folder, log);
            throw;
        }
        catch (MakeMkvException ex)
        {
            await monitor.StopAsync();
            DeleteFolder(folder, log);
            return ex.Message;
        }
        await monitor.StopAsync();

        var created = Directory.GetFiles(folder, "*.mkv");
        monitor.WriteSummary(log, title.Number, created.Length == 1 ? new FileInfo(created[0]).Length : null);
        lock (gate) monitor.AppendCsv(csvPath, disc.Name, title.Number);
        if (result.ExitCode != 0)
        {
            DeleteFolder(folder, log);
            return MakeMkv.ExitFailure(result).Message;
        }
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
            if (!disc.BluRay && (ratio < SizeBandLow || ratio > SizeBandHigh))
            {
                DeleteFolder(folder, log);
                return $"{name} is {ratio:0.000} of the disc title's size, outside {SizeBandLow:0.00}-{SizeBandHigh:0.00}";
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
