// ============================================================
// InterruptedJobs.cs
// ------------------------------------------------------------
// At start-up: what jobs cut off last time left behind (JobTracker; Andy,
// 2026-12-29). Their unfinished files are deleted, as Cancel deletes them,
// and one box offers to continue the jobs. It also lists files in the
// staging folders that no job accounts for; those are left alone, and each
// is listed only once.
//
// A job whose folders can't be reached (an unplugged drive) stays on the
// list and is looked at again at the next start.
// ============================================================

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace TranscodeTools;

internal static class InterruptedJobs
{
    // A job to offer. Blocked: why it can't be continued now, or null.
    private sealed record Offer(TrackedJob Job, string? Blocked);

    // The jobs to continue. The others are off the list.
    public static async Task<List<TrackedJob>> AskAsync(Window owner)
    {
        // Off the UI thread: a drive that has to spin up can take seconds.
        var (offers, problems, leftovers) = await Task.Run(Look);
        leftovers = JobTracker.NewLeftovers(leftovers);
        if (offers.Count == 0 && leftovers.Count == 0) return [];

        // Once the app has finished opening. Its windows (the main one, and the
        // player's panel over it) are still coming up when a quick look ends,
        // and would come up over the box (Andy, 2026-12-29).
        await owner.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);

        var chosen = Show(owner, offers, problems, leftovers);
        foreach (var offer in offers.Where(offer => !chosen.Contains(offer.Job)))
            JobTracker.End(offer.Job);
        return chosen;
    }

    // ── Looking and cleaning up ──────────────────────────────────────

    private static (List<Offer> Offers, List<string> Problems, List<string> Leftovers) Look()
    {
        var offers   = new List<Offer>();
        var problems = new List<string>();

        foreach (var job in JobTracker.Interrupted)
        {
            if (!Directory.Exists(job.Input) || (job.Output.Length > 0 && !Directory.Exists(job.Output))) continue;
            DeleteUnfinished(job, problems);
            offers.Add(new Offer(job, BlockedBy(job)));
        }

        var tracked   = JobTracker.Staged;
        var leftovers = Leftovers().Where(path => !tracked.Any(staged => path.StartsWith(staged, StringComparison.OrdinalIgnoreCase)));
        return (offers, problems, leftovers.ToList());
    }

    private static void DeleteUnfinished(TrackedJob job, List<string> problems)
    {
        var paths = job.Items.Where(item => item.Status != TrackedStatus.Done).SelectMany(item => item.Staged).ToList();
        // The space the backup had set aside.
        if (job.Kind == TrackedKind.Backup) paths.Add(DiskSpace.ReservePath(job.Input, job.Disc));

        foreach (var path in paths)
        {
            try
            {
                DiscStore.DeleteBackup(path);   // a file or a folder
                if (job.Output.Length > 0) RemoveEmptyFolders(Path.GetDirectoryName(path)!, job.Output);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{path}: {ex.Message}");
            }
        }
    }

    private static void RemoveEmptyFolders(string folder, string root)
    {
        while (folder.Length > root.Length && Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
        {
            Directory.Delete(folder);
            folder = Path.GetDirectoryName(folder)!;
        }
    }

    // A backup starts over, so it needs its disc.
    private static string? BlockedBy(TrackedJob job) =>
        job.Kind == TrackedKind.Backup && DriveWith(job) == null ? "put the disc in a drive to continue" : null;

    // The drive holding a backup's disc ("D:\"), or null.
    public static string? DriveWith(TrackedJob job)
    {
        foreach (var drive in DriveInfo.GetDrives().Where(drive => drive.DriveType == DriveType.CDRom))
        {
            try
            {
                if (drive.IsReady && drive.VolumeLabel == job.DiscLabel && drive.TotalSize == job.DiscBytes) return drive.Name;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Its disc can't be read.
            }
        }
        return null;
    }

    // Files in the staging folders of the Output folders used lately, less the
    // rips waiting for the rest of their disc. Rip's Output shares Remux's
    // Input history.
    private static List<string> Leftovers()
    {
        var settings = AppSettings.Instance;
        var folders  = settings.RecentOutputFolders.Select(folder => Path.Combine(folder, RunRemux.StagingFolderName))
            .Concat(settings.RecentInputFolders.Select(folder => Path.Combine(folder, MakeMkvRip.StagingFolderName)));

        var files = new List<string>();
        foreach (var folder in folders.Where(Directory.Exists))
        {
            try
            {
                files.AddRange(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Looked at again at the next start.
            }
        }
        if (files.Count == 0) return files;

        var waiting = settings.RecentRipBackupFolders
            .SelectMany(folder => DiscStore.LoadAll(folder, []))
            .Where(disc => !disc.Complete)
            .SelectMany(disc => disc.Titles)
            .Select(title => title.WaitingFile)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return files.Where(file => !waiting.Contains(file)).ToList();
    }

    // ── The box ──────────────────────────────────────────────────────

    private static List<TrackedJob> Show(Window owner, List<Offer> offers, List<string> problems, List<string> leftovers)
    {
        var content = new StackPanel();
        var ticks   = new List<(CheckBox Tick, TrackedJob Job)>();

        if (offers.Count > 0)
        {
            Say("The app closed before these were finished:");
            foreach (var (job, blocked) in offers)
            {
                var tick = new CheckBox
                {
                    Content             = ThemedDialog.MessageText(Describe(job) + (blocked == null ? "" : $" ({blocked})")),
                    IsChecked           = blocked == null,
                    IsEnabled           = blocked == null,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Margin              = new Thickness(0, 8, 0, 0),
                };
                content.Children.Add(tick);
                ticks.Add((tick, job));
            }
            Say("Unfinished files were deleted; finished ones are kept.\n\n" +
                "Continue: do what is left of the checked jobs.\nCancel: leave them as they are.", 12);
        }
        if (problems.Count > 0)
            Say("These could not be deleted:\n" + Listed(problems), 12);
        if (leftovers.Count > 0)
            Say("These were left in the working folders by an earlier run. They have not been touched:\n" + Listed(leftovers), offers.Count > 0 ? 12 : 0);

        var go = ThemedDialog.MakeButton("Continue", accent: false);
        var no = ThemedDialog.MakeButton(offers.Count > 0 ? "Cancel" : "OK", accent: true);
        no.IsCancel = no.IsDefault = true;

        var win = ThemedDialog.Build(owner, "Interrupted Jobs", content,
            offers.Count > 0 ? DialogIcon.Question : DialogIcon.Information, offers.Count > 0 ? [no, go] : [no]);
        go.Click += (_, _) => win.DialogResult = true;
        foreach (var (tick, _) in ticks)
            tick.Click += (_, _) => ShowGo();
        ShowGo();

        return win.ShowDialog() == true
            ? ticks.Where(t => t.Tick.IsChecked == true).Select(t => t.Job).ToList()
            : [];

        void Say(string text, double above = 0)
        {
            var block = ThemedDialog.MessageText(text);
            block.Margin = new Thickness(0, above, 0, 0);
            content.Children.Add(block);
        }

        void ShowGo() => go.IsEnabled = ticks.Any(t => t.Tick.IsChecked == true);
    }

    private static string Listed(List<string> lines) =>
        string.Join("\n", lines.Take(FileListing.MaxLines)) +
        (lines.Count > FileListing.MaxLines ? $"\n…and {lines.Count - FileListing.MaxLines} more" : "");

    private static string Describe(TrackedJob job)
    {
        if (job.Kind == TrackedKind.Backup) return $"Backup: {job.Disc}";

        var done  = job.Items.Count(item => item.Status == TrackedStatus.Done);
        var count = $"{done} of {job.Items.Count} {(job.Kind == TrackedKind.Rip ? "titles" : "files")} done";
        if (job.Kind == TrackedKind.Rip) return $"Rip: {job.Disc}, {count}";

        var folders = job.Items.Select(item => Path.GetDirectoryName(item.Name)!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var first   = FileListing.PlexTags.Replace(folders[0], "").Trim();
        var more    = folders.Count == 1 ? "" : $" and {folders.Count - 1} more folder{(folders.Count == 2 ? "" : "s")}";
        return $"{job.Kind}: {first}{more}, {count}";
    }
}
