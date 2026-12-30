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
// left when the session's MakeMKV ends part way. The parts of a DVD title
// that MakeMKV leaves out (DvdParts) come last, from a second opening of
// the backup in MakeMKV's manual mode, which only a session has: a run of
// its own can't rip one. Logged to the disc's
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
// own loop). Ripping\ is in the global exclusion list (ExcludedFolders),
// so Remux never lists it.
//
// The finished titles wait there (TitleRecord.WaitingFile) until the rip
// has been through every title, so Remux never sees part of a disc (Andy,
// 2026-12-29). Then each is renamed to its Plex name and moved into its
// folder, <Output>\<movie>\<name>.mkv, or for a TV disc
// <Output>\<show>\Season NN\<name>.mkv (TitleNaming.TargetFolder), on the
// same drive, so the moves are instant, and its folder in Ripping\ is
// deleted. Titles that fail don't hold the others back. After a cancel or a
// crash the finished ones stay waiting, and the next Rip Disc rips only the
// rest.
//
// A movie's main titles and editions carry a resolution label, read from
// the ripped file (MkvVideoSize, ResolutionLabel), as Remux would add it:
// "Title (Year) {tmdb-N}-2160p.mkv" (Andy, 2026-12-22: BLUESBROTHERS_UPK1
// and BLUES_BROTHERS_DOM were both written to one name, the second over
// the first). When the file's name is already taken (Place):
//   - a file agreed to be replaced at Rip Disc is replaced (main titles,
//     editions and episodes are asked about there, as before);
//   - an extra keeps the better copy by Andy's order, 1080p, 2160p, 720p,
//     576p, 480p (ResolutionLabel.ExtraRank); a tie keeps the one already
//     there. Either way the title counts as ripped, its file being there;
//   - anything else (a file that appeared during the rip, or a main title
//     of another disc with the same label) is kept and the title fails
//     with why, so nothing is written over without being asked. The rip
//     stays waiting, as one that can't be moved does: Rip Disc again asks,
//     and only moves it.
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
// disc (TINFO field 11). The range is 0.85-1.00 on a DVD (0.977-0.985
// on nearly every title, but 0.945 on one whose video carries an audio
// track the title doesn't offer: MakeMKV leaves it out, the disc's size
// counts it; Andy, 2026-12-27) and 0.85-1.10 on a Blu-ray (measured 0.914-1.068 on 26
// titles of five discs; Andy, 2026-12-15, to be adjusted if a good rip
// falls outside it). A Blu-ray title under a minute is only logged: those
// measured anywhere from 0.05 to 0.86. A
// rejected title's folder is deleted with whatever is in it, so nothing
// half-made is left looking finished, and the other titles go ahead.
//
// Cancel kills the running MakeMKV, deletes its title's folder and stops;
// the titles already ripped stay waiting. No disk-space check: the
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

// A title to rip and the file it becomes: Target is its folder and name,
// to which a labelled title (TitleNaming.IsLabelled) adds its resolution
// label once ripped. Confirmed is the file agreed to be replaced at Rip
// Disc, null when none was asked about.
public sealed record RipItem(TitleRecord Title, string Target, bool Labelled, string? Confirmed);

public static class MakeMkvRip
{
    public const string StagingFolderName = "Ripping";

    // MakeMKV's PRGT line for the saving job, the part of a run that is
    // the rip itself.
    private const string SavingTask = "PRGT:5024,";

    // The ripped file's size against the title's on the disc.
    private static readonly (double Low, double High) DvdSizeRange    = (0.85, 1.00);
    private static readonly (double Low, double High) BluRaySizeRange = (0.85, 1.10);

    // A Blu-ray title shorter than this has no size range.
    private const int BluRaySizeCheckSeconds = 60;

    // The disc's own folder under Ripping\; each title rips into t<N>\ in it.
    public static string StagingFolder(string outputFolder, string discName) =>
        Path.Combine(outputFolder, StagingFolderName, discName);

    // Rips the items one at a time, in order. `titleStarting` is called before
    // each title with the folder it rips into. `titleDone` is called after
    // every title, ripped or rejected, to save the record. Throws
    // OperationCanceledException on cancel, and IOException /
    // UnauthorizedAccessException if `titleDone` can't save. The log is
    // the caller's RipLog session (the disc's rip.log, group M).
    public static async Task RunAsync(
        string makeMkvPath,
        string mkvMergePath,
        DiscRecord disc,
        string backupPath,
        string outputFolder,
        TextWriter log,
        IReadOnlyList<RipItem> items,
        IProgress<RipProgress> progress,
        Action<TitleRecord, string> titleStarting,
        Action<TitleRecord> titleDone,
        CancellationToken token)
    {
        log.WriteLine($"Disc:    {disc.Name}");
        log.WriteLine($"Backup:  {backupPath}");
        log.WriteLine($"Output:  {outputFolder}");
        log.WriteLine($"Titles:  {string.Join(", ", items.Select(i => i.Title.Label))}");
        log.WriteLine(new string('-', 60));

        var source     = disc.BluRay ? $"file:{backupPath}" : $"iso:{backupPath}";
        var discFolder = StagingFolder(outputFolder, disc.Name);

        // Ripped by an earlier Rip Disc that was cut short.
        var waiting = items.Where(i => IsWaiting(i.Title)).ToList();
        foreach (var item in waiting)
            log.WriteLine($"title {item.Title.Label}: ripped already, waiting in {item.Title.WaitingFile}");
        int ripped = waiting.Count;

        var toRip   = items.Except(waiting).ToList();
        var listed  = toRip.Where(i => !i.Title.IsLeftOut).ToList();
        var leftOut = toRip.Where(i => i.Title.IsLeftOut).ToList();

        MakeMkvSession? session = null;
        try
        {
            if (listed.Count > 0)
            {
                progress.Report(new RipProgress(waiting.Count + 1, items.Count, null));
                session = OpenSession(makeMkvPath, backupPath, null, log, token);
            }

            for (int i = 0; i < listed.Count; i++)
            {
                await RipAsync(listed[i], waiting.Count + i + 1, listed[i].Title.MakeMkvTitle);

                if (session is { HasEnded: true })
                {
                    log.WriteLine("MakeMKV's session has ended. " + OneRunPerTitle);
                    session.Dispose();
                    session = null;
                }
            }

            if (leftOut.Count > 0)
            {
                session?.Dispose();
                session = null;
                progress.Report(new RipProgress(waiting.Count + listed.Count + 1, items.Count, null));
                log.WriteLine();
                log.WriteLine("Parts MakeMKV leaves out, opened in its manual mode");
                session = OpenSession(makeMkvPath, backupPath, Selection(leftOut), log, token);
                if (session != null && session.TitleCount != leftOut.Count)
                {
                    log.WriteLine($"MakeMKV was asked for {leftOut.Count} titles and lists {session.TitleCount}, so none of them is taken.");
                    session.Dispose();
                    session = null;
                }
                for (int i = 0; i < leftOut.Count; i++)
                    await RipAsync(leftOut[i], waiting.Count + listed.Count + i + 1, i);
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

        // Every title has had its turn. Seconds of work, so Cancel no longer
        // counts.
        log.WriteLine();
        foreach (var item in items.Where(i => i.Title.WaitingFile != null))
            await PlaceAsync(item);
        DropUnnamed();
        RemoveIfEmpty(discFolder, outputFolder, log);

        log.WriteLine();
        log.WriteLine($"Done: {items.Count(i => i.Title.FileName != null)} of {items.Count} ripped.");

        var unnamed = TitleNaming.UnnamedListed(disc);
        log.WriteLine();
        log.WriteLine(unnamed.Count == 0
            ? "Every listed title is named."
            : $"Listed titles left unnamed ({unnamed.Count}):");
        foreach (var t in unnamed)
            log.WriteLine($"  title {t.Label}  {t.Duration,8}  {t.DiscPlaylist ?? t.Playlist ?? ""}");

        // One title, in `session` when there is one: `makeMkvTitle` is its
        // number there.
        async Task RipAsync(RipItem item, int index, int? makeMkvTitle)
        {
            var title = item.Title;
            progress.Report(new RipProgress(index, items.Count, session == null ? null : 0));

            log.WriteLine();
            log.WriteLine($"title {title.Label} -> {item.Target}" + (item.Labelled ? " (with its resolution label)" : ""));
            title.FileName    = null;
            title.FileBytes   = 0;
            title.WaitingFile = null;
            var folder = Path.Combine(discFolder, $"t{title.Label}");
            titleStarting(title, folder);
            title.RipError = await RipOneAsync(session, makeMkvPath, disc, item, makeMkvTitle, source,
                folder, log,
                new Relay<double>(done => progress.Report(new RipProgress(index, items.Count, done))),
                token);
            log.WriteLine(title.RipError == null
                ? $"title {title.Label}: ripped, {title.WaitingBytes:N0} bytes"
                : $"title {title.Label}: REJECTED: {title.RipError}");

            if (title.RipError == null) ripped++;
            titleDone(title);
        }

        // Moves a waiting title into place. One that can't go there keeps
        // waiting, unless its file is no good.
        async Task PlaceAsync(RipItem item)
        {
            var title = item.Title;
            var file  = title.WaitingFile!;
            var (failure, placed, keep) = await MakeMkvRip.PlaceAsync(item, file, mkvMergePath, log);
            if (placed != null)
            {
                title.FileName  = placed;
                title.FileBytes = new FileInfo(placed).Length;
                log.WriteLine($"title {title.Label} -> {placed}");
            }
            else
            {
                log.WriteLine($"title {title.Label}: NOT MOVED: {failure}");
            }
            title.RipError = failure;
            if (!keep)
            {
                title.WaitingFile = null;
                DeleteFolder(Path.GetDirectoryName(file)!, log);
            }
            titleDone(title);
        }

        // A title whose name was cleared after it was ripped isn't wanted.
        void DropUnnamed()
        {
            foreach (var title in disc.Titles.Where(t => t.Name.Length == 0 && t.WaitingFile != null))
            {
                log.WriteLine($"title {title.Label} has no name any more, so its rip is deleted");
                DeleteFolder(Path.GetDirectoryName(title.WaitingFile)!, log);
                title.WaitingFile = null;
                titleDone(title);
            }
        }
    }

    // Whether the title's finished rip is still there, whole.
    public static bool IsWaiting(TitleRecord title) =>
        title.WaitingFile is { } file && File.Exists(file) && new FileInfo(file).Length == title.WaitingBytes;

    // The parts as MakeMKV's title selection string, in their order: "3:2"
    // for chapter 2 of title 3.
    private static string Selection(IEnumerable<RipItem> parts) =>
        string.Join(" ", parts.Select(p => $"{p.Title.Number}:{DvdParts.Ranges(p.Title.PartChapters)}"));

    private const string OneRunPerTitle = "Ripping with one MakeMKV run per title.";

    // The backup opened once for all its titles, or for the ones `selection`
    // names, or null, after logging why, when MakeMKV won't do that.
    private static MakeMkvSession? OpenSession(
        string makeMkvPath, string backupPath, string? selection, TextWriter log, CancellationToken token)
    {
        log.WriteLine($"> \"{makeMkvPath}\" guiserver: {backupPath}");
        var timer = Stopwatch.StartNew();
        try
        {
            var session = MakeMkvSession.Open(makeMkvPath, backupPath, MakeMkvInfo.MinLength, selection, log, token);
            log.WriteLine($"{session.Version} opened the backup in {timer.Elapsed.TotalSeconds:0.0} s, {session.TitleCount} titles.");
            return session;
        }
        catch (MakeMkvException ex)
        {
            log.WriteLine($"MakeMKV could not open the backup once for every title: {ex.Message}");
            if (selection == null) log.WriteLine(OneRunPerTitle);
            return null;
        }
    }

    // Rips one title into its own folder, where it waits, in `session`, or
    // with a MakeMKV run of its own when there is none. `number` is MakeMKV's
    // for it there. Null when it ripped; otherwise why not. MakeMKV's output goes to `log`, rip.log. `saving` gets MakeMKV's
    // bar for the saving, from 0 when it starts.
    private static async Task<string?> RipOneAsync(
        MakeMkvSession? session, string makeMkvPath, DiscRecord disc, RipItem item,
        int? number, string source, string folder, TextWriter log, IProgress<double> saving, CancellationToken token)
    {
        var title = item.Title;
        if (number is not int makeMkvTitle)
            return "MakeMKV listed no title number for it";
        if (title.IsLeftOut && session is not { HasEnded: false })
            return "MakeMKV leaves this part out unless asked for it in its manual mode, and could not be asked (see above in rip.log)";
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
            log.WriteLine($"title {title.Label}: {name} is {ratio:0.000} of the disc title's {title.SourceBytes:N0} bytes");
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

        title.WaitingFile  = file;
        title.WaitingBytes = bytes;
        return null;
    }

    // Puts the ripped `file` where it goes, by the rules in the header: the
    // file's place, or why it wasn't put there. Keep: the rip is good and can
    // be put in place later; otherwise the caller deletes its folder. A
    // labelled title's label, and an extra's rank, come from the file's video
    // size.
    private static async Task<(string? Failure, string? Placed, bool Keep)> PlaceAsync(
        RipItem item, string file, string mkvMergePath, TextWriter log)
    {
        var title  = item.Title;
        var extra  = TitleType.SuffixOf(title.Name) != null;
        var target = item.Target;
        var ours   = "";
        if (item.Labelled || extra)
        {
            var (size, problem) = await MkvVideoSize.ReadAsync(mkvMergePath, file, CancellationToken.None);
            if (size != null)
            {
                ours = ResolutionLabel.For(size);
                log.WriteLine($"title {title.Label}: video {size}, {Shown(ours)}");
            }
            else if (item.Labelled)
            {
                return ($"its resolution could not be read: {problem}", null, false);
            }
            else
            {
                log.WriteLine($"title {title.Label}: {problem}");
            }
            if (item.Labelled)
            {
                if (ours.Length == 0) return ($"its video size {size} has no resolution label", null, false);
                target = TitleNaming.WithLabel(target, ours);
            }
        }

        if (File.Exists(target) && !string.Equals(target, item.Confirmed, StringComparison.OrdinalIgnoreCase))
        {
            if (!extra)
                return ($"{target} is already there and was not agreed to be replaced: it was kept, and this rip is waiting in {StagingFolderName}\\", null, true);

            var (theirSize, theirProblem) = await MkvVideoSize.ReadAsync(mkvMergePath, target, CancellationToken.None);
            if (theirSize == null) log.WriteLine($"title {title.Label}: the copy already there: {theirProblem}");
            var theirs = theirSize == null ? "" : ResolutionLabel.For(theirSize);
            if (ResolutionLabel.ExtraRank(ours) >= ResolutionLabel.ExtraRank(theirs))
            {
                log.WriteLine($"title {title.Label}: kept the {Shown(theirs)} copy already at {target}; this {Shown(ours)} rip deleted");
                return (null, target, false);
            }
            log.WriteLine($"title {title.Label}: this {Shown(ours)} rip replaces the {Shown(theirs)} copy at {target}");
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(file, target, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ($"{Path.GetFileName(file)} could not be moved to {target}: {ex.Message}", null, true);
        }
        return (null, target, false);
    }

    private static string Shown(string label) => label.Length > 0 ? label : "unlabelled";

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
