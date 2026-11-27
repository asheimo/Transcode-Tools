// ============================================================
// MakeMkvRip.cs
// ------------------------------------------------------------
// The rip behind Rip mode's Complete: every named title not yet ripped,
// one `makemkvcon -r --noscan --minlength=0 mkv <source> <title> <Output>`
// run each, in title order. Logged to rip.log beside the disc's other
// logs (naming.log, info.log), appended on every Complete.
//
// The source is the backup, as the info run reads it: `iso:<file>` for
// a DVD's image, `file:<folder>` for a Blu-ray's BDMV folder. The title
// is MakeMKV's own number for it (TitleRecord.MakeMkvTitle), which only
// holds with the info run's --minlength (MakeMkvInfo.MinLength), since
// MakeMKV numbers its titles after that filter.
//
// MakeMKV picks the file name itself and has no option to change it
// (measured 2026-11-18, 1.18.3), and a successful run names no file in
// its output (measured 2026-08-14). So each title is written into the
// Output folder itself, and its file is found by comparing the folder's
// .mkv files before and after the run: exactly one new file is the
// title's. That file is renamed to the title's Plex name and moved into
// its movie folder, <Output>\<movie>\<name>.mkv (TitleNaming.MovieFolder),
// on the same drive, so the move is instant. An existing file there was
// confirmed for overwriting before the rip started.
//
// A title is rejected, and its reason kept on the title (RipError) and
// logged, when: MakeMKV has no number for it; it failed the info run's
// check (chapters, or runtime for a Blu-ray title built from a clip); MakeMKV can't be started or exits with an error; the
// run leaves anything other than exactly one new file; or, on a DVD,
// the file is outside 0.95-1.00 of the title's size on the disc (TINFO
// field 11; measured 0.978-0.981 on DVD rips). A Blu-ray's ratio is
// only logged until real rips give a range. A rejected title's new
// files are deleted, so nothing half-made is left looking finished, and
// the next title goes ahead.
//
// Cancel kills MakeMKV, deletes the file being written and stops; the
// titles already ripped keep their files. No disk-space check: the user
// is responsible for space (Andy, 2026-11-19).
//
// Progress: (2/5) and MakeMKV's bar for the run.
//
// While each title rips, RipMonitor samples the drives and MakeMKV's
// CPU: a summary per title in rip.log and every sample in rip_perf.csv
// beside it, to show whether ripping titles side by side would help.
// ============================================================

using System.IO;
using System.Text;

namespace TranscodeTools;

// Title `Index` of `Count`, and MakeMKV's bar for it, 0..1.
public sealed record RipProgress(int Index, int Count, double Fraction);

// A title to rip and the file it becomes.
public sealed record RipItem(TitleRecord Title, string Target);

public static class MakeMkvRip
{
    public const string LogFileName = "rip.log";

    private const double SizeBandLow  = 0.95;
    private const double SizeBandHigh = 1.00;

    // Rips each item in turn into `outputFolder`. `titleDone` is called
    // after every title, ripped or rejected, on the rip's own thread, to
    // save the record. Throws OperationCanceledException on cancel, and
    // IOException / UnauthorizedAccessException if rip.log can't be written.
    public static async Task RunAsync(
        string makeMkvPath,
        DiscRecord disc,
        string backupPath,
        string outputFolder,
        string logPath,
        IReadOnlyList<RipItem> items,
        IProgress<RipProgress> progress,
        Action<TitleRecord> titleDone,
        CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        await using var log = new StreamWriter(logPath, append: true, Encoding.UTF8) { AutoFlush = true };
        log.WriteLine(new string('=', 60));
        log.WriteLine("TranscodeTools Rip Log");
        log.WriteLine($"Run:    {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        log.WriteLine($"Disc:   {disc.Name}");
        log.WriteLine($"Backup: {backupPath}");
        log.WriteLine($"Output: {outputFolder}");
        log.WriteLine($"Titles: {string.Join(", ", items.Select(i => i.Title.Number))}");
        log.WriteLine(new string('-', 60));

        var source  = disc.BluRay ? $"file:{backupPath}" : $"iso:{backupPath}";
        var csvPath = Path.Combine(Path.GetDirectoryName(logPath)!, RipMonitor.CsvFileName);
        int ripped  = 0;
        try
        {
            for (int i = 0; i < items.Count; i++)
            {
                var (title, target) = items[i];
                var index = i + 1;
                progress.Report(new RipProgress(index, items.Count, 0));

                log.WriteLine();
                log.WriteLine($"title {title.Number} -> {target}");
                title.FileName  = null;
                title.FileBytes = 0;
                title.RipError  = await RipOneAsync(makeMkvPath, disc, title, source, backupPath, outputFolder, target, log, csvPath,
                    new Relay<MakeMkvProgress>(p => progress.Report(new RipProgress(index, items.Count, p.Total))),
                    token);

                if (title.RipError == null)
                {
                    ripped++;
                    log.WriteLine($"title {title.Number}: ripped, {title.FileBytes:N0} bytes");
                }
                else
                {
                    log.WriteLine($"title {title.Number}: REJECTED: {title.RipError}");
                }
                titleDone(title);
            }
        }
        catch (OperationCanceledException)
        {
            log.WriteLine();
            log.WriteLine($"Cancelled: {ripped} of {items.Count} ripped.");
            throw;
        }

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

    // Rips one title to `target`. Null when it ripped; otherwise why not.
    private static async Task<string?> RipOneAsync(
        string makeMkvPath, DiscRecord disc, TitleRecord title, string source, string backupPath,
        string outputFolder, string target, StreamWriter log, string csvPath,
        IProgress<MakeMkvProgress> bars, CancellationToken token)
    {
        if (title.MakeMkvTitle is not int makeMkvTitle)
            return "MakeMKV listed no title number for it";
        if (!title.Verified)
            return title.Note.Length > 0 ? $"it failed the info run's check: {title.Note}" : "it failed the info run's check";

        var before = MkvFiles(outputFolder);
        var args = new[]
        {
            "-r", "--noscan", $"--minlength={MakeMkvInfo.MinLength}", "--progress=-same",
            "mkv", source, makeMkvTitle.ToString(), outputFolder,
        };

        var monitor = new RipMonitor(backupPath, outputFolder);
        MakeMkvResult result;
        monitor.Start();
        try
        {
            result = await MakeMkv.RunAsync(makeMkvPath, args, log, bars, token, onStarted: monitor.Attach);
        }
        catch (OperationCanceledException)
        {
            await monitor.StopAsync();
            DeleteNew(outputFolder, before, log);
            throw;
        }
        catch (MakeMkvException ex)
        {
            await monitor.StopAsync();
            DeleteNew(outputFolder, before, log);
            return ex.Message;
        }
        await monitor.StopAsync();

        var created = MkvFiles(outputFolder).Except(before, StringComparer.OrdinalIgnoreCase).ToList();
        monitor.WriteSummary(log, title.Number,
            created.Count == 1 ? new FileInfo(Path.Combine(outputFolder, created[0])).Length : null);
        monitor.AppendCsv(csvPath, disc.Name, title.Number);
        if (result.ExitCode != 0)
        {
            DeleteNew(outputFolder, before, log);
            return MakeMkv.ExitFailure(result).Message;
        }
        if (created.Count != 1)
        {
            DeleteNew(outputFolder, before, log);
            return created.Count == 0
                ? "MakeMKV wrote no new file into the Output folder"
                : $"MakeMKV wrote {created.Count} new files, not one: {string.Join(", ", created)}";
        }

        var file  = Path.Combine(outputFolder, created[0]);
        var bytes = new FileInfo(file).Length;
        if (title.SourceBytes > 0)
        {
            var ratio = (double)bytes / title.SourceBytes;
            log.WriteLine($"title {title.Number}: {created[0]} is {ratio:0.000} of the disc title's {title.SourceBytes:N0} bytes");
            if (!disc.BluRay && (ratio < SizeBandLow || ratio > SizeBandHigh))
            {
                DeleteNew(outputFolder, before, log);
                return $"{created[0]} is {ratio:0.000} of the disc title's size, outside {SizeBandLow:0.00}-{SizeBandHigh:0.00}";
            }
        }
        else if (!disc.BluRay)
        {
            DeleteNew(outputFolder, before, log);
            return "MakeMKV gave no size for it, so its rip can't be checked";
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(file, target, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            DeleteNew(outputFolder, before, log);
            return $"{created[0]} could not be moved to {target}: {ex.Message}";
        }

        title.FileName  = target;
        title.FileBytes = bytes;
        return null;
    }

    // The .mkv files directly in the Output folder, by name.
    private static HashSet<string> MkvFiles(string folder) =>
        Directory.GetFiles(folder, "*.mkv")
                 .Select(f => Path.GetFileName(f))
                 .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // Deletes the .mkv files the run added to the Output folder: a half-made
    // or rejected rip left there would look like a finished one.
    private static void DeleteNew(string folder, HashSet<string> before, StreamWriter log)
    {
        foreach (var name in MkvFiles(folder).Except(before, StringComparer.OrdinalIgnoreCase))
        {
            var path = Path.Combine(folder, name);
            try
            {
                File.Delete(path);
                log.WriteLine($"deleted: {path}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.WriteLine($"could not be deleted: {path}: {ex.Message}");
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
