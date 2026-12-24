// ============================================================
// RipJob.cs
// ------------------------------------------------------------
// One row in the disc list, and the job behind it: the info job, or
// Rip Disc's rip (RipView.RipDisc_Click).
//
// One row per disc in the Backup folder: added when a disc's backup
// completes, and rebuilt from disk when a Backup folder loads (see
// RipView.RebuildJobs). The row shows Ready, Starting (Load Disc clicked,
// the player not yet playing) or Active (in the player)
// and one
// button: Load Disc / Stop, or Cancel while the disc's job runs. A
// failure turns the row red, its message in Status with a link beside it
// (Andy, 2026-12-01: the red row replaces the failure message boxes):
// View log, opening the disc's log folder, with Write Log Files on; Show
// Output with it off (group M, the same as Remux's Run window). Step is
// the disc's next step (Info, Naming, then Complete).
//
// Output holds what the disc's jobs printed, for Show Output (JobOutput,
// RipLog.cs).
//
// The info job runs by itself after a backup, and on a Backup folder
// load for a disc whose info never finished: for a DVD the title table
// (DiscTitles.ReadDvd) and then MakeMKV's info, for a Blu-ray MakeMKV's
// info with mkvmerge's chapter check (MakeMkvInfo). It works from the
// backup, so Drive is only where the disc was backed up from. A job
// outlives the drive it started from, which is why it is its own
// object rather than state on the drive row. It runs off the UI
// thread and reports through IProgress<string>.
// ============================================================

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TranscodeTools;

public sealed class RipJob : INotifyPropertyChanged
{
    private CancellationTokenSource? _cancel;

    public string Disc  { get; }
    public string Drive { get; }

    // The Backup folder the disc was backed up under. Kept on the job
    // because the view's Backup folder can be changed while it runs.
    public string BackupFolder { get; }

    // `output`: the disc's output so far, when a backup done again
    // replaces its row.
    public RipJob(string disc, string drive, string backupFolder, JobOutput? output = null)
    {
        Disc         = disc;
        Drive        = drive;
        BackupFolder = backupFolder;
        Output       = output ?? new JobOutput(disc, backupFolder);
    }

    // What the disc's backup, info run, player and rip printed this
    // session (JobOutput). It rolls; a backup done again carries it on.
    public JobOutput Output { get; private set; }

    // Marked complete: the disc starts a new, empty output. The old one
    // isn't wiped, so a window showing it keeps it until it is closed.
    public void NewOutput() => Output = new JobOutput(Disc, BackupFolder);

    // While the job runs, Info. Otherwise the disc's next step.
    private JobStep _step = JobStep.Info;
    public JobStep Step
    {
        get => _step;
        set { if (_step == value) return; _step = value; OnPropertyChanged(); }
    }

    // What the job is doing now while it runs, and what came of it when
    // it stops. A failure leaves the program's own message here.
    private string _status = "ready";
    public string Status
    {
        get => _status;
        set { if (_status == value) return; _status = value; OnPropertyChanged(); OnPropertyChanged(nameof(ShownStatus)); }
    }

    // A failed job's row turns red. The text stays the theme's colour.
    private bool _isError;
    public bool IsError
    {
        get => _isError;
        set
        {
            if (_isError == value) return;
            _isError = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShownStatus));
        }
    }

    // The red row's link: View log when the failure was written to the
    // disc's logs, Show Output when Write Log Files was off. Fixed when
    // the job fails, so a later Preferences change doesn't relabel it.
    private bool _failureLogged;
    public string FailureLinkText => _failureLogged ? "View log" : "Show Output";

    // Load Disc has been clicked and the player is not playing the disc
    // yet. The first load of Java can take a while, so the row says
    // something is happening (Andy, 2026-12-08).
    private bool _isStarting;
    public bool IsStarting
    {
        get => _isStarting;
        set
        {
            if (_isStarting == value) return;
            _isStarting = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShownStatus));
            OnPropertyChanged(nameof(PlayText));
        }
    }

    // Whether this disc is the one in the player.
    private bool _isPlaying;
    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            if (_isPlaying == value) return;
            _isPlaying = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShownStatus));
            OnPropertyChanged(nameof(PlayText));
        }
    }

    // How the disc's last job ended when that isn't a failure ("Taken out
    // of queue", "Cancelled", "Complete: 2 of 2 ripped"), kept on the row
    // until the disc is next used (Load Disc, a new job), since the row is
    // where you look, not the status line (Andy, 2026-12-01). Null for none.
    private string? _result;
    public string? Result
    {
        get => _result;
        private set { if (_result == value) return; _result = value; OnPropertyChanged(); OnPropertyChanged(nameof(ShownStatus)); }
    }

    public void ShowResult(string result) => Result = result;
    public void ClearResult() => Result = null;

    // The Status column: a running or failed job's own message, otherwise
    // Starting until the player is playing the disc, Active while it is,
    // then the last result, then Ready.
    public string ShownStatus =>
        IsRunning || IsError ? Status
        : IsStarting         ? "Starting"
        : IsPlaying          ? "Active"
        :                      Result ?? "Ready";

    // The row's button: Cancel while the job runs, the way the drive row's
    // Backup button turns to Cancel during a backup.
    public string PlayText =>
        IsRunning ? "Cancel"
        : IsPlaying || IsStarting ? "Stop"
        : "Load Disc";

    private JobState _state = JobState.Ready;
    public JobState State
    {
        get => _state;
        private set
        {
            if (_state == value) return;
            _state = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsRunning));
            OnPropertyChanged(nameof(ShownStatus));
            OnPropertyChanged(nameof(PlayText));
        }
    }

    public bool IsRunning => State == JobState.Running;

    public CancellationToken Token => _cancel?.Token ?? CancellationToken.None;

    public void Begin()
    {
        _cancel  = new CancellationTokenSource();
        IsError  = false;
        Result   = null;
        State    = JobState.Running;
    }

    public void Cancel()
    {
        if (!IsRunning) return;
        Status = "Cancelling...";
        _cancel?.Cancel();
    }

    // A failure: the row turns red with `status`. The reason is also put
    // in the output, unless the job's log already said it last. Ends the
    // job when it is running; a failure after it (marking the disc
    // complete, the player) just marks the row.
    public void Fail(string status)
    {
        Output.AddUnlessLast($"Failed: {status}");
        _failureLogged = RipLog.Enabled;
        OnPropertyChanged(nameof(FailureLinkText));
        if (IsRunning)
        {
            Finish(status, true);
            return;
        }
        Status  = status;
        IsError = true;
    }

    public void Finish(string status, bool isError)
    {
        Status  = status;
        IsError = isError;
        State   = JobState.Finished;
        _cancel?.Dispose();
        _cancel = null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public enum JobState { Ready, Running, Finished }

// A disc's steps after its backup, in order. Info is the job; Naming is
// done in the title list. Complete: marked complete in the naming step
// (DiscRecord.Complete).
public enum JobStep { Info, Naming, Complete }

// The DVD title table, read from a mounted backup.
public static class DiscTitles
{
    // The disc's titles, and the cells each one plays by its number, for the
    // info run to find the chapters MakeMKV leaves out (DvdParts).
    public sealed record DvdTitles(List<TitleRecord> Titles, Dictionary<int, IReadOnlyList<IfoCell>> Cells);

    // One title record per entry in VIDEO_TS.IFO's title table, with its
    // contents (TitleRecord.Contains): the other titles of its title set
    // whose playing cells it all plays. A playing cell is one with more
    // than 0 seconds of playback; the 0-second cells that end most program
    // chains are each chain's own menu jump or still, play no video, and
    // would hide every composite (Andy, 2026-11-30, measured on SB30NNW1).
    // Runs on a background thread: nothing here touches the UI.
    public static DvdTitles ReadDvd(string sourcePath)
    {
        var videoTs = IfoReader.FindVideoTs(sourcePath);
        var titles  = Ifo.ReadTitles(IfoReader.ReadVmg(videoTs), IfoReader.VmgFileName)
            .Select(t => new TitleRecord
            {
                Number   = t.Number,
                Vts      = t.Vts,
                VtsTitle = t.VtsTitle,
                Angles   = t.Angles,
                Chapters = t.Chapters,
            })
            .ToList();

        var vtsIfos = new Dictionary<int, byte[]>();
        var playing = new Dictionary<TitleRecord, HashSet<string>>();
        var cells   = new Dictionary<int, IReadOnlyList<IfoCell>>();
        foreach (var title in titles)
        {
            if (!vtsIfos.TryGetValue(title.Vts, out var ifo))
                vtsIfos[title.Vts] = ifo = IfoReader.ReadVts(videoTs, title.Vts);
            cells[title.Number] = Ifo.ReadTitleCells(ifo, title.VtsTitle, IfoReader.VtsFileName(title.Vts));
            playing[title] = cells[title.Number]
                .Where(c => c.Seconds > 0)
                .Select(c => $"{title.Vts}:{c.VobId}:{c.CellId}")
                .ToHashSet();
        }
        MakeMkvInfo.SetContents(playing);
        return new DvdTitles(titles, cells);
    }
}
