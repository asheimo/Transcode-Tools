// ============================================================
// RipView.xaml.cs
// ------------------------------------------------------------
// Rip mode's content. The Backup and Output Directory pickers and their
// history, the optical drive list, and one list of the Backup folder's
// discs (the jobs list), each with its next step; the disc records
// under <Backup>\Rip\<DISC>\ back it (DiscStore has the layout). A disc row's Load Disc
// lists its titles below and plays its backup in the player
// (DiscPlayer) in the middle panel; Stop stops it. The player takes the
// arrow keys and Enter while it has focus (click it to give it focus);
// each pick, once the disc is back on its menu, opens a Played box
// with what the disc's record has from the info stage for the titles
// played. Player messages go to the disc's player.log and output
// (RipLog). The player is created the first time a disc is played,
// closed when Rip mode is left, and disposed when the app closes.
//
// Tab is for naming only (Andy, 2026-12-27): player, the selected title's
// Name, its Type, back to the player; Shift+Tab goes the other way
// (RipView_PreviewKeyDown). Alt+F, Alt+A and Alt+R are Find, Apply and
// Rip Disc, and Alt+D goes to the disc list (AltKeys), where Enter loads
// or stops the disc.
//
// The title list (a DataGrid) is where titles are named. It has one row
// per listed title, from the disc's record (TitleNaming.BuildRows): the
// Name cell edits in place, the Type dropdown picks Main title, Edition
// or a Plex extras type, and one Apply button above the list saves every
// changed row to the record. Rip Disc rips the named titles into the
// Output folder under their Plex names (MakeMkvRip) and then marks the
// disc complete; each title's # cell turns green or red as it rips. Up
// to Preferences' Discs ripped at once rip together; a Rip Disc over
// that is Queued (RipQueue). A failure turns its disc row red, with View
// log beside the message when a log holds the details; Rip Disc's end
// is reported on the status line (Andy, 2026-12-01: no message boxes for
// it; ShowCompleteMessages brings the success and cancel ones back for
// looking into an odd run).
//
// Above the list sit the disc's name (the movie's name, typed to fix a
// badly labelled disc), Find, the Multiple Titles box and the match.
// Find searches TMDB (Tmdb.cs) for movies and TV shows matching the
// disc's name and lists them, marked Movie or TV, to pick from
// (TmdbPickDialog); the list ends with "No match: name it as a Movie /
// TV show". Naming waits for Find (Andy, 2026-11-27): the list stays
// locked, with a line saying why, until a match or the No match line is
// picked. A TV disc then asks which season it holds, Specials for a bonus
// disc (Andy, 2026-11-30): its episodes come from that season and its
// extras rip into its folder. The main title and its editions are named from the pick, "Title (Year)
// {tmdb-N}", or with No match from the typed name alone. Typing in the
// name drops the match and locks naming again, since the match was found
// for the old name. On a Multiple Titles disc each main title takes its
// own name in its row, Find searches movies for the selected row, and
// naming does not wait for the disc's Find. These are saved by Apply
// with the names.
//
// The drive row owns the backup. Its button reads Backup, then
// Cancel while MakeMKV runs (the row fills green with MakeMKV's own
// progress), then Eject on success or Log on failure (the row turns
// red). Nothing appears in the jobs list until a backup completes. Its
// right-click menu ejects the drive.
//
// With Preferences' automatic backup on, a disc put in is backed up by
// itself (Andy, 2026-12-30). A disc already in a drive when the app opens
// or Rip mode is switched to waits for the button. It is the same backup,
// boxes included; one that comes while a box is open waits for it
// (StartInsertedBackups). With automatic eject on, every completed backup
// ejects its disc.
//
// Clicking Backup checks disk space first (DiskSpace): too little and
// a message box refuses it. A running backup holds its space in a
// reserve file that shrinks as the ISO grows.
//
// A completed backup adds a row to the disc list and starts its info
// job (RunInfoJobAsync), which works from the backup, not the drive. A
// DVD's title table is read first: the ISO is mounted with no drive
// letter by IsoMount, VIDEO_TS.IFO is read, the ISO is unmounted. Then
// `makemkvcon info` on the backup (MakeMkvInfo), which for a Blu-ray
// also checks each playlist's chapters with mkvmerge. The record is
// saved when it finishes. A Backup folder load starts the same job for
// any disc whose info never finished. The disc is not needed after its
// backup, so Eject is safe at any time.
// ============================================================

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace TranscodeTools;

public partial class RipView : UserControl
{
    // ── Collections the view binds to ────────────────────────────────
    public ObservableCollection<OpticalDriveRow> Drives { get; } = new();
    public ObservableCollection<RipJob>          Jobs   { get; } = new();
    public ObservableCollection<NamingRow>       TitleRows { get; } = new();

    // The disc records in the Backup folder. The jobs list shows one row
    // per disc; a selected row's record supplies its titles.
    private readonly List<DiscRecord> _records = new();

    // The Backup folder currently loaded, or "" before one is chosen: Rip's
    // working folder (ISO\, Rip\, Logs\). The Output folder, where the
    // rips land: the folder Remux reads.
    private string _backupFolder = "";
    private string _output       = "";

    // The disc whose titles are listed, while the left column shows titles.
    private DiscRecord? _selectedDisc;

    // The listed disc's name, match and Multiple Titles box, as being
    // edited above the list. Null while no disc's titles are listed.
    private DiscIdentity? _identity;

    // Guards the disc name box and the Multiple Titles box while they are
    // set from code, so only the user's own changes count.
    private bool _suppressDiscHeader;

    // Each refresh takes a ticket. A slow refresh that finishes after a
    // newer one started throws its result away, so the list always shows
    // the latest scan.
    private int _driveRefreshTicket;

    // The optical drive letters MakeMKV's drive map was last read for.
    // The map is read again only when they change (a drive added or
    // removed), not when a disc goes in or out (MakeMkv, drive map).
    private string _driveMapLetters = "";

    // Drives whose new disc is waiting for its automatic backup to start.
    private readonly Queue<OpticalDriveRow> _insertedDiscs = new();

    // Whether the box asking for a Backup folder has been shown for them.
    private bool _askedForFolder;

    // The window's message hook, used to hear about discs being inserted
    // or ejected. Held so it can be removed when the view unloads.
    private HwndSource? _hwndSource;

    // Guards the pickers' SelectionChanged while their history lists are
    // being repopulated from code (same pattern as MainWindow's boxes).
    private bool _suppressFolderSelection;

    // ISOs with a job reading them. A second job on the same ISO waits
    // its turn: both would share one mount, and the first to finish
    // would unmount it under the other.
    private readonly HashSet<string> _busyIsos = new(StringComparer.OrdinalIgnoreCase);

    // The discs Rip Disc is ripping, and those queued behind the limit.
    private readonly RipQueue _ripQueue = new();

    // The player, created the first time a disc is played. The disc it is
    // playing, that disc's row (which turns red if the player fails), and
    // the disc's player.log and, with verbose logging, vlc.log sessions
    // (RipLog). VLC's messages arrive on its own threads, so _vlcLog is
    // read once into a local before use.
    private DiscPlayer? _player;
    private DiscRecord? _playerDisc;
    private RipJob?     _playerJob;
    private RipLogSession? _playerLog;
    private volatile RipLogSession? _vlcLog;

    // Each disc's naming.log session, open from the first line written
    // until its titles are cleared (Stop, another disc, a new Backup
    // folder) or the app closes. Keyed by "<Backup>|<DISC>".
    private readonly Dictionary<string, RipLogSession> _namingLogs = new(StringComparer.OrdinalIgnoreCase);

    // The close of the disc last played, still stopping VLC on a worker
    // thread (DiscPlayer.CloseAsync). Anything that needs the disc fully
    // closed - opening the next one, moving or reading its backup - awaits
    // it first. Each close chains onto the one before.
    private Task _playerClosing = Task.CompletedTask;

    // Each Load Disc takes a ticket; one that waited on a close and finds a
    // newer ticket was overtaken by another Load Disc and opens nothing.
    private int _playTicket;

    // Whether the player has the keys (its border is green). Cleared only
    // when focus moves to another control in the main window
    // (PlayerFrame_LostKeyboardFocus): a click on VideoView's overlay moves
    // focus into the overlay's own window, and a message box takes it to
    // its own, and neither takes the keys away.
    private bool _playerHasKeys;

    private const string KeyboardOnlyText =
        "The player only takes the keyboard: use the arrow keys to move and Enter to choose.";

    private const string NoDiscPlayingText = "Click Load Disc on a disc to play it.";

    private const string SelectDiscText = "Click Load Disc on a disc above to see its titles.";

    // The message boxes for a Rip Disc that finished or was cancelled. Off
    // (Andy, 2026-12-01): the row and the status line say it. Set true and
    // rebuild to have them back while looking into an odd run. Failures
    // never use a box: the row turns red, with View log.
    private static readonly bool ShowCompleteMessages = false;

    // How long a finished disc's row reads "Moving ISO to Completed" before
    // it leaves the list (MarkCompleteAsync).
    private static readonly TimeSpan MoveShownFor = TimeSpan.FromSeconds(5);

    public RipView()
    {
        InitializeComponent();
        DriveList.ItemsSource = Drives;
        JobList.ItemsSource   = Jobs;
        TitleList.ItemsSource = TitleRows;
        ListFill.Attach(DriveList, DriveDiscColumn);
        ListFill.Attach(JobList, JobStatusColumn);
        ClearTitles(SelectDiscText);

        // The player's overlay is in a window of its own, so its keys don't
        // pass through this view.
        PlayerOverlay.PreviewKeyDown += RipView_PreviewKeyDown;

        // Not on a complete disc, where Apply reads Edit and would reopen it.
        _ = new AltKeys(this,
            new AltKey(Key.D, JobList, Press: FocusDiscList, When: () => Jobs.Count > 0),
            new AltKey(Key.F, FindButton),
            new AltKey(Key.A, ApplyButton, When: () => _selectedDisc is { Complete: false }),
            new AltKey(Key.R, RipDiscButton));

        // A Rip log that can't be written stops nothing; the status line
        // says which file, once (RipLogWriter, on its own thread).
        RipLogWriter.Failed += (path, message) => Dispatcher.BeginInvoke(() =>
            StatusText.Text = $"{Path.GetFileName(path)} for {Path.GetFileName(Path.GetDirectoryName(path))} " +
                              $"could not be written: {message}");

        // Leaving Rip mode stops the disc; closing the app releases VLC
        // (MainWindow.OnClosing calls ReleasePlayerAsync).
        // Leaving Rip mode also hides the player's overlay: it sits in
        // LibVLCSharp's own see-through window over the app, which LibVLCSharp
        // hides only when the VideoView unloads, and a mode switch only
        // collapses this view. With its content collapsed that window is fully
        // transparent and lets clicks through (Andy, 2026-11-26).
        IsVisibleChanged += (_, _) =>
        {
            PlayerOverlay.Visibility = IsVisible ? Visibility.Visible : Visibility.Collapsed;
            if (!IsVisible) ClosePlayer();
        };

        // A disc put in while a box was open starts once it closes.
        ComponentDispatcher.LeaveThreadModal += (_, _) => Dispatcher.BeginInvoke(StartInsertedBackups);
    }

    // Loaded fires once the view is in the window, even while it is
    // collapsed, so the drive list is ready before Rip mode is shown.
    private void RipView_Loaded(object sender, RoutedEventArgs e)
    {
        RefreshFolderHistory();
        HookDeviceChanges();
        App.Forget(RefreshDrivesAsync());
    }

    private void RipView_Unloaded(object sender, RoutedEventArgs e)
    {
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource = null;
    }

    // ── Backup / Output folders ──────────────────────────────────────
    // Public so the main window's File menu can call them. Backup keeps its
    // own history list; Output shares Remux's Input history, since the
    // folder Rip writes to is the folder Remux reads.

    public void BrowseBackup()
    {
        var dialog = new OpenFolderDialog { Title = "Select Backup Directory" };
        if (dialog.ShowDialog() != true) return;
        LoadBackup(dialog.FolderName);
    }

    public void BrowseOutput()
    {
        var dialog = new OpenFolderDialog { Title = "Select Output Directory" };
        if (dialog.ShowDialog() != true) return;
        LoadOutput(dialog.FolderName);
    }

    public void ClearBackupHistory()
    {
        if (!Confirm("Clear the backup directory history?", "Clear Backup History", "Clear")) return;

        AppSettings.Instance.RecentRipBackupFolders.Clear();
        AppSettings.Instance.Save();
        RefreshFolderHistory();
    }

    // The list it clears is Remux's Input history too.
    public void ClearOutputHistory()
    {
        if (!Confirm("Clear the output directory history?", "Clear Output History", "Clear")) return;

        AppSettings.Instance.RecentInputFolders.Clear();
        AppSettings.Instance.Save();
        RefreshFolderHistory();
    }

    private void BackupButton_Click(object sender, RoutedEventArgs e) => BrowseBackup();
    private void OutputButton_Click(object sender, RoutedEventArgs e) => BrowseOutput();

    private void BackupBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFolderSelection) return;
        if (BackupBox.SelectedItem is not string selected) return;
        LoadBackup(selected);
    }

    private void OutputBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFolderSelection) return;
        if (OutputBox.SelectedItem is not string selected) return;
        LoadOutput(selected);
    }

    // Rip's tools are asked for when a folder is set, not once work is under
    // way (Andy, 2026-12-15). Without them the folder isn't set, and both
    // boxes go back to the folders they showed. That waits until the box has
    // finished with the pick that brought us here.
    private bool RipToolsReady()
    {
        if (ToolPaths.Ready((MainWindow)Window.GetWindow(this), UserMode.Rip)) return true;
        Dispatcher.BeginInvoke(() => RefreshFolderHistory(_backupFolder, _output));
        return false;
    }

    // Shared by Browse and history selection so both behave the same.
    private void LoadBackup(string folder)
    {
        if (!RipToolsReady()) return;
        if (!MayDropChanges())
        {
            Dispatcher.BeginInvoke(() => RefreshFolderHistory(_backupFolder, _output));
            return;
        }
        MakeMkv.ReadDrivesIfNeeded(AppSettings.Instance.MakeMKV_Path);

        AppSettings.Instance.AddRecentRipBackup(folder);
        AppSettings.Instance.Save();
        RefreshFolderHistory(backupText: folder);

        _backupFolder = folder;

        // Reserve files left by a power cut; ones a running backup holds
        // refuse deletion and stay.
        DiskSpace.SweepReserve(folder);

        LoadDiscs();
        RebuildJobs();
        StartInsertedBackups();
    }

    // Nothing is read from the Output folder until the rip writes to it.
    private void LoadOutput(string folder)
    {
        if (!RipToolsReady()) return;
        MakeMkv.ReadDrivesIfNeeded(AppSettings.Instance.MakeMKV_Path);

        AppSettings.Instance.AddRecentInput(folder);
        AppSettings.Instance.Save();
        RefreshFolderHistory(outputText: folder);

        _output = folder;
    }

    // Repopulates both dropdowns from saved history. Text is set inside the
    // suppress block; clearing SelectedItem instead would also clear Text
    // on an editable ComboBox (see RefreshHistoryDropdowns in MainWindow).
    private void RefreshFolderHistory(string? backupText = null, string? outputText = null)
    {
        _suppressFolderSelection = true;

        var currentBackup = backupText ?? BackupBox.Text;
        var currentOutput = outputText ?? OutputBox.Text;
        BackupBox.ItemsSource = AppSettings.Instance.RecentRipBackupFolders.ToList();
        OutputBox.ItemsSource = AppSettings.Instance.RecentInputFolders.ToList();
        BackupBox.Text = currentBackup;
        OutputBox.Text = currentOutput;

        _suppressFolderSelection = false;
    }

    // ── Disc records ─────────────────────────────────────────────────

    private void LoadDiscs()
    {
        ClearTitles(SelectDiscText);
        CloseNamingLogs();
        _records.Clear();

        var problems = new List<string>();
        foreach (var disc in DiscStore.LoadAll(_backupFolder, problems))
            _records.Add(disc);

        var loaded = DiscCountText();
        StatusText.Text = problems.Count == 0
            ? loaded
            : $"{loaded} Could not read {problems.Count}: {string.Join("; ", problems)}";
        StatusText.ToolTip = problems.Count == 0 ? null : string.Join("\n", problems);
    }

    private string DiscCountText() =>
        _records.Count == 1 ? "1 disc loaded." : $"{_records.Count} discs loaded.";

    // ── Drives ───────────────────────────────────────────────────────
    // Windows reports a mounted ISO as an optical drive too, so a mounted
    // image shows up in this list for now.

    private async Task RefreshDrivesAsync()
    {
        int ticket = ++_driveRefreshTicket;

        // Reading a drive that is spinning up can block for seconds, so the
        // scan runs off the UI thread.
        var readings = await Task.Run(() => DriveInfo.GetDrives()
            .Where(d => d.DriveType == DriveType.CDRom)
            .Select(d => ReadDrive(d))
            .ToList());

        if (ticket != _driveRefreshTicket) return;

        // MakeMKV's drive map, read in the background at the first refresh
        // (the view loads at app start) and again when the letters change.
        // Without MakeMKV set up yet, a Rip folder's tool check starts it.
        var letters = string.Join(",", readings.Select(r => r.Letter).Order(StringComparer.OrdinalIgnoreCase));
        if (readings.Count > 0 && letters != _driveMapLetters &&
            ToolPaths.Found(AppSettings.Instance.MakeMKV_Path))
        {
            _driveMapLetters = letters;
            MakeMkv.ReadDrives(AppSettings.Instance.MakeMKV_Path);
        }

        // Rows are updated in place rather than rebuilt: a row carries its
        // backup, and a disc inserted in another drive must not reset it.
        foreach (var row in Drives.ToList())
            if (!readings.Any(r => r.Letter.Equals(row.Letter, StringComparison.OrdinalIgnoreCase)) &&
                row.State != DriveState.BackingUp)
                Drives.Remove(row);

        foreach (var reading in readings)
        {
            var row = Drives.FirstOrDefault(r => r.Letter.Equals(reading.Letter, StringComparison.OrdinalIgnoreCase));
            if (row != null)
            {
                var inserted = reading.HasDisc && (!row.HasDisc || reading.Label != row.Label);
                row.Update(reading.Label, reading.HasDisc, reading.IsImage);
                if (inserted && !reading.IsImage && !_insertedDiscs.Contains(row))
                {
                    _insertedDiscs.Enqueue(row);
                    _askedForFolder = false;
                }
                continue;
            }

            row = new OpticalDriveRow(reading.Letter, reading.Label, reading.HasDisc, reading.IsImage);
            int at = 0;
            while (at < Drives.Count && string.Compare(Drives[at].Letter, row.Letter, StringComparison.OrdinalIgnoreCase) < 0)
                at++;
            Drives.Insert(at, row);
        }

        // The disc count from LoadDiscs takes the status line once an
        // Backup folder is loaded; until then it reports the drives and
        // says what is needed before a disc can start.
        if (_backupFolder.Length == 0)
        {
            var found = readings.Count switch
            {
                0 => "No optical drives found.",
                1 => "1 optical drive found.",
                _ => $"{readings.Count} optical drives found."
            };
            StatusText.Text = readings.Count == 0 ? found : $"{found} Choose a Backup Directory to start a disc.";
        }

        StartInsertedBackups();
    }

    // Backs up the discs just put in, as a click on Backup would. While a
    // box is open they wait, so an automatic backup's own box never opens
    // over it. A disc gets one try: cancelled, or turned down in a box, it
    // is left for the Backup button. So is one put in outside Rip mode. With
    // no Backup folder chosen yet a box asks for one, and the discs start
    // once it is (Andy, 2026-12-30: only a disc already in when the app opens
    // or Rip mode is switched to is left alone).
    private void StartInsertedBackups()
    {
        if (!IsVisible || !AppSettings.Instance.AutoBackup)
        {
            _insertedDiscs.Clear();
            return;
        }
        if (_backupFolder.Length == 0)
        {
            if (_askedForFolder || ComponentDispatcher.IsThreadModal || !_insertedDiscs.Any(d => d.HasDisc)) return;
            _askedForFolder = true;
            ShowMessage("Choose a Backup Directory. The backup starts once you have.",
                "No Backup Directory", DialogIcon.Information);
            return;
        }
        while (!ComponentDispatcher.IsThreadModal && _insertedDiscs.TryDequeue(out var drive))
            if (drive is { State: DriveState.Idle, HasDisc: true })
                App.Forget(BackupAsync(drive));
    }

    // One button per drive row. What it does follows the row's state:
    // Backup, Cancel, Eject or Log.
    private async void DriveButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not OpticalDriveRow drive) return;

        switch (drive.State)
        {
            case DriveState.Idle:      await BackupAsync(drive); break;
            case DriveState.BackingUp: drive.CancelBackup();      break;
            case DriveState.Done:      await EjectAsync(drive);  break;
            case DriveState.Failed:    OpenBackupLog(drive);     break;
        }
    }

    // ── Backup ───────────────────────────────────────────────────────

    // continued: a backup cut off last time, starting over under its own name
    // (InterruptedJobs).
    private async Task BackupAsync(OpticalDriveRow drive, TrackedJob? continued = null)
    {
        // A disc read late at start-up can start by itself just as the backup
        // it was cut off from is continued.
        if (drive.State == DriveState.BackingUp) return;

        // Each refusal says what is wrong. The button's IsEnabled already
        // covers a missing disc, but if the two ever disagree a silent
        // return leaves a button that does nothing at all.
        if (!drive.HasDisc)
        {
            StatusText.Text = $"{drive.Letter} reports no disc. Eject and reinsert it, or wait for the drive to spin up.";
            return;
        }
        if (_backupFolder.Length == 0)
        {
            ShowMessage(
                "Please set a backup folder.",
                "No Backup Directory", DialogIcon.Warning);
            return;
        }

        if (!ToolsReady("Backup", BackupTools(drive))) return;
        var makeMkv = AppSettings.Instance.MakeMKV_Path;

        // The disc's name is its volume label, or the one given with Rename
        // when that is already used. It names the ISO, the rip folder and the
        // log, so a label that cannot be a file name has to stop here rather
        // than half way through.
        if (drive.Label == "(no label)" || drive.Label.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
        {
            StatusText.Text = $"{drive.Letter} cannot be backed up: \"{drive.Label}\" cannot be used as a file name.";
            return;
        }

        var backupFolder = continued?.Input ?? _backupFolder;
        if ((continued?.Disc ?? NameForBackup(drive.Label, backupFolder)) is not { } name) return;

        // The old ISO is deleted only after the space check below has passed.
        var isoPath   = DiscStore.IsoPath(backupFolder, name);
        var overwrite = DiscStore.BackupExists(isoPath);

        // Space: the disc's reported size x ReservationFactor must fit in
        // free space now. An ISO about to be overwritten counts as free.
        // Running backups need no adding up: their space is held on disk
        // by their reserve files, so free space already excludes it.
        long needed, free, discBytes;
        try
        {
            discBytes = new DriveInfo(drive.Letter).TotalSize;
            needed = DiskSpace.ReservationFor(discBytes);
            free   = DiskSpace.FreeBytes(backupFolder);
            if (overwrite) free += DiscStore.BackupBytes(isoPath);
        }
        catch (Exception ex) when (ex is IOException or Win32Exception or UnauthorizedAccessException)
        {
            StatusText.Text = $"{name}: disk space could not be checked: {ex.Message}";
            return;
        }

        if (free < needed)
        {
            ShowMessage(
                "Insufficient Disk Space Available",
                "Insufficient Disk Space", DialogIcon.Warning);
            return;
        }

        if (overwrite)
        {
            try
            {
                DiscStore.DeleteBackup(isoPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                StatusText.Text = $"{name}: the existing backup could not be removed: {ex.Message}";
                return;
            }
        }

        // A backup of a disc seen before redoes everything after it: its row
        // leaves the jobs list and its record is deleted now, so neither
        // shows the previous run's results while the new backup runs. A
        // row comes back, ready, when the new backup completes, carrying on
        // the disc's output (it rolls; only Complete starts a new one).
        JobOutput? earlierOutput = null;
        if (FindJob(name, backupFolder) is { } oldJob)
        {
            earlierOutput = oldJob.Output;
            Jobs.Remove(oldJob);
        }
        try
        {
            DiscStore.DeleteRecord(backupFolder, name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = $"{name}: the old record could not be deleted: {ex.Message}";
            return;
        }
        if (backupFolder.Equals(_backupFolder, StringComparison.OrdinalIgnoreCase) &&
            _records.FirstOrDefault(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } oldDisc)
        {
            if (ReferenceEquals(_selectedDisc, oldDisc)) ClearTitles(SelectDiscText);
            _records.Remove(oldDisc);
        }

        // Claim the space before anything else can: clicks are handled one
        // at a time on this thread, so the next click's check already sees
        // this reservation gone from free space.
        SpaceReservation reservation;
        try
        {
            reservation = SpaceReservation.Create(backupFolder, name, needed);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = $"{name}: space could not be reserved: {ex.Message}";
            return;
        }

        var tracked = continued ?? new TrackedJob
        {
            Kind      = TrackedKind.Backup,
            Input     = backupFolder,
            Disc      = name,
            DiscLabel = drive.Label,
            DiscBytes = discBytes,
            Items     = [new TrackedItem { Name = isoPath }],
        };
        JobTracker.Begin(tracked);
        JobTracker.Set(tracked, isoPath, TrackedStatus.Running, [isoPath]);

        // The backup's lines go to the disc's backup.log (with Write Log
        // Files on) and to the drive's output, which the disc's row takes
        // over once the backup succeeds.
        drive.BeginBackup(name, backupFolder, RipLog.Enabled);
        using var log = RipLog.Open(backupFolder, name, RipLogKind.Backup, drive.Output);
        if (name != drive.Label) log.WriteLine($"Label: {drive.Label}");
        StatusText.Text = $"Backing up {name} from {drive.Letter}.";

        // Progress is created here, on the UI thread, so its callbacks
        // come back to the UI thread and can touch the row's bindings.
        var progress = new Progress<MakeMkvProgress>(bars => drive.Progress = bars.Total);

        using var shrinkStop = new CancellationTokenSource();
        var shrinking = ShrinkWhileRunningAsync(reservation, () => DiscStore.BackupBytes(isoPath), shrinkStop.Token);

        try
        {
            await Task.Run(() => BackupJob.RunAsync(
                makeMkv, drive.Letter, name, isoPath, log, progress, drive.BackupToken));

            drive.FinishBackup(DriveState.Done);
            var job = AddOrResetJob(name, drive.Letter, backupFolder, earlierOutput);
            job.Output.AddRange(drive.Output);
            StatusText.Text = $"{name} backed up to {isoPath}.";
            App.Forget(RunInfoJobAsync(job));
        }
        catch (OperationCanceledException)
        {
            drive.FinishBackup(DriveState.Idle);
            StatusText.Text = $"{name} backup cancelled.";
        }
        catch (Exception ex) when (ex is MakeMkvException or IOException or UnauthorizedAccessException)
        {
            // Every failure is visible and carries the program's own
            // message rather than a house one that hides it. BackupJob logs
            // MakeMKV's failures itself; a file error is logged here.
            if (ex is not MakeMkvException) log.WriteLine($"Failed: {ex.Message}");
            drive.FinishBackup(DriveState.Failed);
            StatusText.Text = $"{name} backup failed: {ex.Message}";
        }
        finally
        {
            // Success, failure or cancel: stop shrinking and close the
            // reserve file, which deletes it and frees what it still held.
            shrinkStop.Cancel();
            try { await shrinking; } catch (OperationCanceledException) { }
            reservation.Dispose();
            JobTracker.End(tracked);
        }

        if (drive.State == DriveState.Done && drive.CanEject && AppSettings.Instance.EjectAfterBackup)
            await EjectAsync(drive);
    }

    // ── Continuing jobs ──────────────────────────────────────────────

    // Carries on a backup or rip that was cut off last time. One that can't
    // start again says why, and is off the list.
    public async Task ContinueAsync(TrackedJob tracked)
    {
        if (!tracked.Input.Equals(_backupFolder, StringComparison.OrdinalIgnoreCase)) LoadBackup(tracked.Input);
        if (tracked.Input.Equals(_backupFolder, StringComparison.OrdinalIgnoreCase))
        {
            if (tracked.Kind == TrackedKind.Backup)
            {
                var letter = await Task.Run(() => InterruptedJobs.DriveWith(tracked));
                await RefreshDrivesAsync();
                if (letter != null && Drives.FirstOrDefault(row => letter.StartsWith(row.Letter, StringComparison.OrdinalIgnoreCase)) is { } drive)
                    await BackupAsync(drive, tracked);
                else
                    StatusText.Text = $"{tracked.Disc} was not backed up: its disc is no longer in a drive.";
            }
            else
            {
                await ContinueRipAsync(tracked);
            }
        }
        JobTracker.End(tracked);
    }

    // The titles still to rip go to the files agreed at Rip Disc. The disc is
    // marked complete at the end, as then.
    private async Task ContinueRipAsync(TrackedJob tracked)
    {
        LoadOutput(tracked.Output);
        if (!tracked.Output.Equals(_output, StringComparison.OrdinalIgnoreCase)) return;

        var disc = _records.FirstOrDefault(d => d.Name.Equals(tracked.Disc, StringComparison.OrdinalIgnoreCase));
        var job  = FindJob(tracked.Disc, tracked.Input);
        if (disc == null || job is not { IsRunning: false } || !DiscStore.BackupExists(DiscStore.IsoPath(tracked.Input, tracked.Disc)))
        {
            StatusText.Text = $"The rip of {tracked.Disc} could not continue: its backup or record is no longer there.";
            return;
        }

        var labels = tracked.Items.Select(item => item.Name).ToHashSet();
        var items  = ItemsToRip(TitleNaming.NamedNotRipped(disc).Where(t => labels.Contains(t.Label)), disc, tracked.Output)
            .Select(item => ExpectedFile(item) is { } file && tracked.Overwrite.Contains(file, StringComparer.OrdinalIgnoreCase)
                ? item with { Confirmed = file }
                : item)
            .ToList();
        await RipAsync(disc, job, items, tracked);
    }

    // The name to back a disc up under, starting from its label: the label
    // itself when nothing has that name, or once Overwrite is picked, or the
    // name given with Rename, which is checked the same way (Andy,
    // 2026-12-15: discs can share a label). Null, after saying why, when the
    // backup isn't to start. Judged on what is on disk, so it holds with
    // Write Log Files off too. A running backup is looked for first: part way
    // through, its half-written ISO would read as one to overwrite.
    private string? NameForBackup(string name, string backupFolder)
    {
        while (true)
        {
            // A new backup redoes everything after it, and a running read of
            // this disc would have its ISO pulled out from under it.
            if (FindJob(name, backupFolder) is { IsRunning: true })
            {
                StatusText.Text = $"{name} is being read. Back it up again once the read finishes.";
                return null;
            }

            // The player holds the backup open; overwriting it would delete it
            // under VLC (a Blu-ray's BDMV folder could be left half deleted).
            if (_playerDisc is { } playing && _playerJob is { } playingJob &&
                playing.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                playingJob.BackupFolder.Equals(backupFolder, StringComparison.OrdinalIgnoreCase))
            {
                ShowMessage($"Stop {name} in the player first.", "Backup", DialogIcon.Warning);
                return null;
            }

            var running = DiscStore.BackupRunning(backupFolder, name);
            var used    = running                                                       ? "is being backed up now."
                        : DiscStore.BackupExists(DiscStore.IsoPath(backupFolder, name)) ? "already exists."
                        : DiscStore.ProcessedBefore(backupFolder, name)                 ? "has been processed before."
                        :                                                                 null;
            if (used == null) return name;

            switch (BackupNameDialog.AskTaken(Window.GetWindow(this), $"{name} {used}", offerOverwrite: !running))
            {
                case NameTakenChoice.Overwrite:
                    return name;
                case NameTakenChoice.Rename when BackupNameDialog.AskName(Window.GetWindow(this), name) is { } typed:
                    name = typed;
                    break;
                default:
                    StatusText.Text = $"{name} left as it was.";
                    return null;
            }
        }
    }

    // Every couple of seconds, hands back reserved space equal to what the
    // job has written so far (`written` measures it: the ISO for a backup,
    // the .mkv files for a rip). A tick that can't read the files or
    // resize the reserve is skipped; the next one tries again.
    private static async Task ShrinkWhileRunningAsync(SpaceReservation reservation, Func<long> written, CancellationToken token)
    {
        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), token);
            try
            {
                reservation.Shrink(written());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    // Whether the tools `work` needs are still there (ToolPaths), checked at
    // Backup and Rip Disc. The folders' check (RipToolsReady) comes first, so
    // this asks only when a tool has gone since. If one goes after this, the
    // tool failing to start says so on the disc's row.
    private bool ToolsReady(string work, params Tool[] tools) =>
        ToolPaths.Ready((MainWindow)Window.GetWindow(this), work, tools);

    // The info run after a Blu-ray's backup checks its chapters with mkvmerge.
    private static Tool[] BackupTools(OpticalDriveRow drive) =>
        Directory.Exists($@"{drive.Letter.TrimEnd('\\')}\BDMV")
            ? [Tool.MakeMkv, Tool.MkvMerge]
            : [Tool.MakeMkv];

    // A question in the app's look (ConfirmDialog), its button named for
    // what it does (Andy, 2026-12-01: no Yes/No); an overwrite question's
    // button reads Continue in every mode (Andy, 2026-12-01). cancelIsDefault: Enter
    // answers Cancel. Used on the questions asked before a job runs or
    // overwrites (Andy, 2026-11-29).
    private bool Confirm(string message, string caption, string confirmLabel, bool cancelIsDefault = false) =>
        ConfirmDialog.Show(Window.GetWindow(this), message, caption, confirmLabel, cancelIsDefault);

    // Every message box in Rip mode is in the app's look with Windows' own
    // icon (MessageDialog; Andy, 2026-12-01), and owned by the main window:
    // it opens centred on the app and stays above it, even when it pops up
    // while another program is in front (a rip finishing in the background)
    // (Andy, 2026-11-26: an owner-less box opened under the app).
    private void ShowMessage(string text, string caption, DialogIcon icon, string? moreInfoUrl = null) =>
        MessageDialog.Show(Window.GetWindow(this), text, caption, icon, moreInfoUrl);

    // Find's failures link to the keys page only when the key is the trouble.
    private static string? KeyHelp(LookupException ex) => ex.KeyRefused ? WebLink.LookupKeys : null;

    // A failed backup's Log button: the disc's log folder when the backup
    // was logged, as View log on a disc row; otherwise its output.
    private void OpenBackupLog(OpticalDriveRow drive)
    {
        if (drive.BackupLogged)
            OpenLogFolder(drive.BackupFolder, drive.BackupDisc);
        else
            ShowOutput(drive.Output);
    }

    // Opens <Backup>\Logs\<DISC>\ in Explorer, as Remux's View Log opens its
    // run's log folder (group M: the same experience in every mode).
    // With nothing to open, says why in a box rather than the status
    // line, so it isn't missed (Andy, 2026-12-04). The app can't tell
    // why logs are missing, so the box gives both reasons. Logs that
    // exist with logging off open after a box saying no new ones are
    // being written; the box comes first so Explorer doesn't hide it.
    private void OpenLogFolder(string backupFolder, string disc)
    {
        var folder = RipLog.Folder(backupFolder, disc);
        if (!RipLog.HasLogs(backupFolder, disc))
        {
            ShowMessage(RipLog.Enabled
                    ? $"No logs were found for {disc}. Logging was not enabled when this disc was processed, or its logs have been deleted."
                    : $"Logging is not enabled, so no logs will be written for {disc}. Turn on Write Log Files in Preferences → Logging.",
                "View Log", DialogIcon.Information);
            return;
        }
        if (!RipLog.Enabled)
            ShowMessage(RipLog.DisabledWarning, "View Log", DialogIcon.Information);
        Process.Start("explorer.exe", $"\"{folder}\"");
    }

    // Opens a disc's output window, or brings it forward.
    public void ShowOutput(JobOutput output) => OutputWindow.Show(Window.GetWindow(this), output);

    // Everything Show Output can open, for the Window menu: each disc with
    // output, and a failed backup's output while its drive row holds it.
    public List<JobOutput> OutputSources() =>
        Jobs.Where(j => j.Output.Count > 0).Select(j => j.Output)
            .Concat(Drives.Where(d => d.State == DriveState.Failed && d.Output.Count > 0).Select(d => d.Output))
            .ToList();

    // Right-click on a drive row.
    private async void EjectMenu_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is OpticalDriveRow drive)
            await EjectAsync(drive);
    }

    private async Task EjectAsync(OpticalDriveRow drive)
    {
        try
        {
            await Task.Run(() => OpticalDrive.Eject(drive.Letter));
        }
        catch (Win32Exception ex)
        {
            StatusText.Text = $"{drive.Letter} could not be ejected: {ex.Message}";
            return;
        }

        // The drive reports the change itself; refreshing here as well
        // covers a drive that does not.
        App.Forget(RefreshDrivesAsync());
    }

    // ── Jobs ─────────────────────────────────────────────────────────

    // Load Disc / Stop, or Cancel while the disc's job runs.
    private async void PlayButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not RipJob job) return;

        if (job.IsRunning) job.Cancel();
        else               await LoadOrStopAsync(job);
    }

    // Enter on a disc's row (Andy, 2026-12-27): Load Disc or Stop, as the
    // button. On a disc whose job runs the button reads Cancel, and a stray
    // Enter must not end a rip, so there it lists the titles, as a click on
    // the row does. The row stays selected after a Stop, so Enter loads the
    // disc again.
    private void JobList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.OriginalSource is not ListViewItem { DataContext: RipJob job }) return;
        e.Handled = true;
        if (e.IsRepeat) return;

        if (job.IsRunning)
        {
            WatchJob(job);
            return;
        }
        var stopping = job.IsPlaying || job.IsStarting;
        App.Forget(LoadOrStopAsync(job));
        if (stopping) JobList.SelectedItem = job;
    }

    // Alt+D: the keys go to the loaded disc's row, or the selected one, or
    // the first.
    private void FocusDiscList()
    {
        var job = _playerJob ?? JobList.SelectedItem as RipJob ?? Jobs[0];
        JobList.SelectedItem = job;
        JobList.ScrollIntoView(job);
        JobList.UpdateLayout();
        (JobList.ItemContainerGenerator.ContainerFromItem(job) as ListViewItem)?.Focus();
    }

    // Load Disc lists the disc's titles and plays it; Stop stops it and
    // clears the titles, so the panel never shows a disc that isn't loaded.
    private async Task LoadOrStopAsync(RipJob job)
    {
        if (!MayDropChanges()) return;
        if (job.IsPlaying || job.IsStarting)
        {
            job.IsStarting = false;
            ClearTitles(SelectDiscText);   // also stops the player
            JobList.SelectedItem = null;
        }
        else
        {
            // Load Disc uses the disc again: its last result is cleared.
            // Its output rolls on; the player's session adds its own header.
            // The row reads Starting until the player is playing the disc
            // (OnPlayerStarted); it is drawn before anything else runs, since
            // the player's start can hold the window (the first load of Java).
            job.ClearResult();
            job.IsStarting = true;
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
            try
            {
                await OpenTitlesAsync(job);
            }
            finally
            {
                // A Load Disc that opened nothing (no backup, the player
                // could not start, another Load Disc came after) isn't starting.
                if (!ReferenceEquals(_playerJob, job)) job.IsStarting = false;
            }
        }
    }

    // Clicking the row of a disc whose job runs lists its titles, locked,
    // so a rip can be watched after leaving it. Its backup is busy, so it
    // is not played; Load Disc plays it once the job finishes. Any other
    // row is only selected. Only a click does this: the arrow keys pass over
    // such a row on the way to another, and listing it would close the disc
    // in the player and drop names not yet applied.
    private void JobList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var clicked = Mouse.LeftButton == MouseButtonState.Pressed || Mouse.RightButton == MouseButtonState.Pressed;
        if (clicked && JobList.SelectedItem is RipJob { IsRunning: true } job) WatchJob(job);
    }

    private void WatchJob(RipJob job)
    {
        if (_selectedDisc?.Name.Equals(job.Disc, StringComparison.OrdinalIgnoreCase) == true) return;
        if (!MayDropChanges()) return;

        ClosePlayer();
        ShowTitlesFor(job);
        ShowPlayerPlaceholder($"{job.Disc} is busy. Load Disc plays it once its job finishes.");
    }

    private void CancelJob_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is RipJob job)
            job.Cancel();
    }

    // The link on a red disc row: View log opens the disc's log folder;
    // Show Output (Write Log Files off) its output.
    private void FailureLink_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkContentElement)?.DataContext is not RipJob job) return;
        if (job.FailureLinkText == "View log")
            OpenLogFolder(job.BackupFolder, job.Disc);
        else
            ShowOutput(job.Output);
    }

    // Right-click on a disc row: Show Output, and View Log, which is always
    // on the menu (OpenLogFolder says why when there is nothing to open).
    private void ShowOutput_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is RipJob job)
            ShowOutput(job.Output);
    }

    private void ViewLogMenu_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is RipJob job)
            OpenLogFolder(job.BackupFolder, job.Disc);
    }

    // Lists the disc's titles below and selects its row, so the row shows
    // which disc is open. Selecting a row by clicking it lists nothing.
    // Also plays the disc's backup in the player.
    // The disc's disc.json is read again first, so a change made outside the
    // app since the Backup folder loaded is what the list shows, the way
    // Remux and Transcode read a file's settings each time it is selected
    // (Andy, 2026-11-28; G-T11). Load Disc is only offered while no job runs
    // on the disc, so the record a running job saves to is never swapped out
    // from under it.
    private async Task OpenTitlesAsync(RipJob job)
    {
        JobList.SelectedItem = job;
        if (!job.IsRunning && job.BackupFolder.Equals(_backupFolder, StringComparison.OrdinalIgnoreCase) &&
            RefreshDiscEntry(job.Disc) &&
            _records.FirstOrDefault(d => d.Name.Equals(job.Disc, StringComparison.OrdinalIgnoreCase)) is { } disc)
            UpdateJobRow(disc);
        ShowTitlesFor(job);
        await PlayDiscAsync(job);
    }

    // Rebuilds the disc list from what is on disk in the Backup folder: one
    // row per disc with a record in Rip\, and one per backup in ISO\ with no
    // record yet. A disc whose backup is still being written by a drive row
    // is left out until that backup completes. A disc whose backup is only
    // in Completed\ is left out too, the way a finished Remux folder leaves
    // the folder list; moving its ISO back to ISO\ by hand lists it again,
    // still complete, for Edit to reopen. A disc backed up again after it was
    // completed has a backup in both, and is listed. Running jobs are left alone, since they are
    // real work in progress; every other row is rebuilt. A disc whose info
    // never finished (no record, or a record with no title joined) gets its
    // info job started, as it would have after its backup. A backup a crash
    // left half-written fails that info run, and its row turns red.
    private void RebuildJobs()
    {
        foreach (var job in Jobs.Where(j => !j.IsRunning).ToList())
            Jobs.Remove(job);

        var backingUp = Drives.Where(d => d.State == DriveState.BackingUp)
                              .Select(d => d.BackupDisc)
                              .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var names = _records.Select(r => r.Name)
                            .Concat(DiscStore.BackupNames(_backupFolder))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .Where(n => !backingUp.Contains(n));
        ListDiscs(names);
    }

    // Adds a row for each of the discs that has none and belongs in the
    // list: its backup is in ISO\, or it has none at all and isn't complete.
    private void ListDiscs(IEnumerable<string> names)
    {
        var unfinished = new List<RipJob>();
        foreach (var name in names)
        {
            if (FindJob(name, _backupFolder) != null) continue;   // running

            var hasBackup = DiscStore.BackupExists(DiscStore.IsoPath(_backupFolder, name));
            var record    = _records.FirstOrDefault(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (!hasBackup && (record is not { Complete: false } ||
                               DiscStore.BackupExists(DiscStore.CompletedPath(_backupFolder, name)))) continue;

            var job = new RipJob(name, "", _backupFolder);
            if (record != null)
            {
                job.Status = RecordCounts(record);
                job.Step   = NextStep(record);
                if (record.Titles.Count(t => t.WaitingFile != null) is > 0 and var waiting)
                    job.ShowResult($"{waiting} ripped, waiting in Ripping");
            }
            AddJob(job);
            if (job.Step == JobStep.Info && hasBackup) unfinished.Add(job);
        }

        foreach (var job in unfinished)
            App.Forget(RunInfoJobAsync(job));
    }

    // ── Manage Files ─────────────────────────────────────────────────

    // The discs under the folder that a job, the player, the title list or a
    // running backup is using.
    public HashSet<string> DiscsInUse(string backupFolder)
    {
        bool Here(string folder) => folder.Equals(backupFolder, StringComparison.OrdinalIgnoreCase);

        var discs = Jobs.Where(j => (j.IsRunning || ReferenceEquals(j, _playerJob)) && Here(j.BackupFolder)).Select(j => j.Disc)
            .Concat(Drives.Where(d => d.State == DriveState.BackingUp && Here(d.BackupFolder)).Select(d => d.BackupDisc))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (_selectedDisc != null && Here(_backupFolder)) discs.Add(_selectedDisc.Name);
        return discs;
    }

    // These discs' backups were restored or deleted: their rows are made
    // again from what is on disk now.
    public void BackupsChanged(string backupFolder, IEnumerable<string> discs)
    {
        if (!backupFolder.Equals(_backupFolder, StringComparison.OrdinalIgnoreCase)) return;

        var idle = discs.Except(DiscsInUse(backupFolder), StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var disc in idle)
            if (FindJob(disc, backupFolder) is { } job) Jobs.Remove(job);
        ListDiscs(idle);
    }

    // A backup of a disc that already has a row resets that row rather
    // than adding a second one for the same backup.
    private RipJob AddOrResetJob(string disc, string drive, string backupFolder, JobOutput? output)
    {
        var existing = FindJob(disc, backupFolder);
        if (existing != null && !existing.IsRunning)
            Jobs.Remove(existing);
        var job = new RipJob(disc, drive, backupFolder, output);
        AddJob(job);
        return job;
    }

    // Rows are kept in disc-name order.
    private void AddJob(RipJob job)
    {
        int at = 0;
        while (at < Jobs.Count && string.Compare(Jobs[at].Disc, job.Disc, StringComparison.OrdinalIgnoreCase) < 0)
            at++;
        Jobs.Insert(at, job);
    }

    private RipJob? FindJob(string disc, string backupFolder) =>
        Jobs.FirstOrDefault(j =>
            j.Disc.Equals(disc, StringComparison.OrdinalIgnoreCase) &&
            j.BackupFolder.Equals(backupFolder, StringComparison.OrdinalIgnoreCase));

    // The next step for a disc with a record: Info until MakeMKV's info run
    // has joined a title, then Naming. A disc is Complete only once it has
    // been marked complete (DiscRecord.Complete).
    private static JobStep NextStep(DiscRecord record) =>
        record.Complete                            ? JobStep.Complete
        : record.Titles.Any(t => t.RipName != null) ? JobStep.Naming
        :                                             JobStep.Info;

    // The row's counts: the titles the list shows, and how many are named.
    private static string RecordCounts(DiscRecord record)
    {
        var titles = record.Titles.Where(t => TitleNaming.IsListed(t, record)).ToList();
        var named  = titles.Count(t => t.Name.Length > 0);
        return named == 0 ? Count(titles.Count, "title") : $"{Count(titles.Count, "title")}, {named} named";
    }

    // The info job, from the disc's backup:
    //   DVD      the title table: the ISO is mounted with no drive letter,
    //            VIDEO_TS.IFO is read through its volume path, and the ISO
    //            is unmounted again whether the read succeeds, fails or is
    //            cancelled. Then `makemkvcon info` on the ISO file itself.
    //   Blu-ray  `makemkvcon info` on the BDMV folder, then mkvmerge's
    //            chapter check for each playlist (MakeMkvInfo).
    // The record is created here, so a backup redone starts from nothing,
    // and saved when the job finishes.
    private async Task RunInfoJobAsync(RipJob job)
    {
        var backup = DiscStore.IsoPath(job.BackupFolder, job.Disc);

        if (_busyIsos.Contains(backup))
        {
            job.Status = $"{job.Disc} is already being read.";
            return;
        }
        if (!DiscStore.BackupExists(backup))
        {
            job.Status = $"{backup} was not found.";
            return;
        }
        if (ReferenceEquals(_playerJob, job)) ClosePlayer();
        await _playerClosing;

        job.Begin();
        job.Step = JobStep.Info;
        _busyIsos.Add(backup);
        var makeMkv  = AppSettings.Instance.MakeMKV_Path;
        var mkvMerge = AppSettings.Instance.MKVMerge_Path;

        // Created here, on the UI thread, so its callbacks come back to the
        // UI thread and can touch the job's bindings.
        var progress = new Progress<string>(message => job.Status = message);

        using var log = RipLog.Open(job.BackupFolder, job.Disc, RipLogKind.Info, job.Output);
        try
        {
            var record = new DiscRecord
            {
                Name       = job.Disc,
                SourcePath = backup,
                BluRay     = Directory.Exists(backup),
                CreatedUtc = DateTime.UtcNow,
            };
            var dvdCells = new Dictionary<int, IReadOnlyList<IfoCell>>();
            if (!record.BluRay)
                (record.Titles, dvdCells) = await ReadDvdTitlesAsync(job, backup);

            job.Status = "running MakeMKV info";
            await Task.Run(() => MakeMkvInfo.RunAsync(makeMkv, mkvMerge, backup, log, record, dvdCells, progress, job.Token));
            await Task.Run(() => DiscStore.Save(job.BackupFolder, record));

            job.Step = NextStep(record);
            job.Finish(RecordCounts(record), false);
        }
        catch (OperationCanceledException)
        {
            job.Finish("Cancelled.", false);
            job.ShowResult("Cancelled");
        }
        catch (Exception ex) when (ex is MakeMkvException or IsoMountException or DiscSourceException
                                      or IfoFormatException or IOException or UnauthorizedAccessException)
        {
            // Every failure is visible and carries the program's own
            // message rather than a house one that hides it. Anything else
            // is a bug and goes to the app's unexpected-error handler.
            // MakeMkvInfo logs MakeMKV's failures itself; anything before
            // or after MakeMKV (the DVD title table, saving) is logged here.
            if (ex is not MakeMkvException) log.WriteLine($"Failed: {ex.Message}");
            job.Fail(ex.Message);
        }
        finally
        {
            _busyIsos.Remove(backup);

            // Only this disc's record is reloaded, so names being typed for
            // another disc are kept.
            // The status line's disc count follows, since the job may have
            // just created the disc's record.
            if (job.BackupFolder.Equals(_backupFolder, StringComparison.OrdinalIgnoreCase) &&
                RefreshDiscEntry(job.Disc))
                StatusText.Text = DiscCountText();
        }
    }

    // Reloads one disc's record into the disc list without touching what
    // the view is showing. A record that can no longer be read leaves the
    // list, and the reason goes to the status line. False when a record
    // could not be read.
    private bool RefreshDiscEntry(string discName)
    {
        var problems = new List<string>();
        var fresh = DiscStore.LoadAll(_backupFolder, problems)
                             .FirstOrDefault(d => d.Name.Equals(discName, StringComparison.OrdinalIgnoreCase));
        if (problems.Count > 0)
            StatusText.Text = $"Could not read {problems.Count} record(s): {string.Join("; ", problems)}";

        var at = _records.FindIndex(d => d.Name.Equals(discName, StringComparison.OrdinalIgnoreCase));
        if (fresh == null)
        {
            if (at >= 0) _records.RemoveAt(at);
            return problems.Count == 0;
        }
        if (at >= 0)
        {
            _records[at] = fresh;
            return problems.Count == 0;
        }

        at = 0;
        while (at < _records.Count && string.Compare(_records[at].Name, fresh.Name, StringComparison.OrdinalIgnoreCase) < 0)
            at++;
        _records.Insert(at, fresh);
        return problems.Count == 0;
    }

    // Mounts the DVD's ISO, reads its title table, and unmounts it again
    // before returning, so nothing after this holds the mount.
    private async Task<DiscTitles.DvdTitles> ReadDvdTitlesAsync(RipJob job, string isoPath)
    {
        IsoMount? mount = null;
        try
        {
            // The mount is not cancelled part way: stopping PowerShell in
            // the middle could leave the image mounted. Cancel takes effect
            // as soon as the mount returns.
            job.Status = "mounting ISO";
            mount = await IsoMount.MountAsync(isoPath);
            job.Token.ThrowIfCancellationRequested();

            job.Status = "reading the title table";
            return await Task.Run(() => DiscTitles.ReadDvd(mount.VolumePath), job.Token);
        }
        finally
        {
            if (mount?.Ours == true)
            {
                try
                {
                    await IsoMount.DismountAsync(isoPath);
                }
                catch (IsoMountException ex)
                {
                    // The job's own result stays on the row; the unmount
                    // problem goes to the status line so neither hides the
                    // other.
                    StatusText.Text = $"{job.Disc}: the ISO could not be unmounted: {ex.Message}";
                }
            }
        }
    }

    private static string Count(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";

    // IsImage: a mounted ISO, not a disc in a real drive.
    private sealed record DriveReading(string Letter, string Label, bool HasDisc, bool IsImage);

    private static DriveReading ReadDrive(DriveInfo drive)
    {
        var letter  = drive.Name.TrimEnd('\\');
        var isImage = OpticalDrive.IsImage(letter);
        try
        {
            if (!drive.IsReady) return new DriveReading(letter, "No disc", false, isImage);
            var label = string.IsNullOrEmpty(drive.VolumeLabel) ? "(no label)" : drive.VolumeLabel;
            return new DriveReading(letter, label, true, isImage);
        }
        catch (IOException)
        {
            return new DriveReading(letter, "No disc", false, isImage);
        }
    }

    // Windows broadcasts WM_DEVICECHANGE to every top-level window when a
    // disc is inserted (DBT_DEVICEARRIVAL) or ejected (DBT_DEVICEREMOVECOMPLETE).
    // Listening on the main window's handle is enough; no registration needed
    // for volume changes.
    private const int WM_DEVICECHANGE          = 0x0219;
    private const int DBT_DEVICEARRIVAL        = 0x8000;
    private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;

    private void HookDeviceChanges()
    {
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource = PresentationSource.FromVisual(this) as HwndSource;
        _hwndSource?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_DEVICECHANGE)
        {
            long evt = wParam.ToInt64();
            if (evt == DBT_DEVICEARRIVAL || evt == DBT_DEVICEREMOVECOMPLETE)
                App.Forget(RefreshDrivesAsync());
        }
        return IntPtr.Zero;
    }

    // ── Titles of the selected disc ────────────────────────────────

    // A disc with a record lists its titles; one not yet analysed has none.
    private void ShowTitlesFor(RipJob? job)
    {
        if (job == null)
        {
            ClearTitles(SelectDiscText);
            return;
        }

        var disc = _records.FirstOrDefault(d => d.Name.Equals(job.Disc, StringComparison.OrdinalIgnoreCase));
        if (disc == null)
        {
            ClearTitles($"{job.Disc} has no titles until its info run has finished.");
            return;
        }
        ShowDiscTitles(disc);
    }

    // Lists the disc's titles from its record, the first one selected.
    private void ShowDiscTitles(DiscRecord disc)
    {
        _selectedDisc = disc;
        _identity     = new DiscIdentity(disc);
        _identity.PropertyChanged += Identity_PropertyChanged;

        _suppressDiscHeader = true;
        DiscNameBox.Text              = _identity.ShownName;
        MultipleTitlesCheck.IsChecked = _identity.Multiple;
        _suppressDiscHeader = false;

        TitleRows.Clear();
        var shownExtras = TitleType.ShownExtras(AppSettings.Instance.RipHiddenExtraTypes);
        foreach (var row in TitleNaming.BuildRows(disc, _identity, shownExtras))
        {
            row.PropertyChanged += NamingRow_PropertyChanged;
            TitleRows.Add(row);
        }

        DiscTitlesHeader.Visibility  = Visibility.Visible;
        TitlesPlaceholder.Visibility = Visibility.Collapsed;
        TitleList.Visibility         = Visibility.Visible;
        TitleList.SelectedIndex     = TitleRows.Count > 0 ? 0 : -1;
        UpdateNamingLock();
        UpdateDiscHeader();
        UpdatePanelButtons();
    }

    // No disc's titles: the list area says why, and the player stops.
    private void ClearTitles(string message)
    {
        if (_selectedDisc is { } shown) CloseNamingLog(shown);
        _selectedDisc = null;
        _identity     = null;
        TitleRows.Clear();
        ClosePlayer();

        DiscTitlesHeader.Visibility  = Visibility.Collapsed;
        NamingWaitsText.Visibility   = Visibility.Collapsed;
        TitleList.Visibility         = Visibility.Collapsed;
        TitlesPlaceholder.Text       = message;
        TitlesPlaceholder.Visibility = Visibility.Visible;
    }

    // Right-click on a disc row: open its folder, <Backup>\Rip\<DISC>\. The
    // menu item's DataContext is the row's RipJob, inherited from the row.
    private void OpenDiscFolder_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not RipJob job) return;

        var folder = DiscStore.DiscFolder(job.BackupFolder, job.Disc);
        if (!Directory.Exists(folder))
        {
            ShowMessage(
                $"The folder for {job.Disc} was not found:\n{folder}",
                "Folder Not Found", DialogIcon.Warning);
            return;
        }
        Process.Start("explorer.exe", $"\"{folder}\"");
    }

    // ── The naming loop ──────────────────────────────────────────────

    // Tab moves between the player and the selected title's Name and Type
    // and nowhere else in Rip mode (Andy, 2026-12-27).
    private void RipView_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Tab || Keyboard.Modifiers is not (ModifierKeys.None or ModifierKeys.Shift)) return;
        MoveInNamingLoop(back: Keyboard.Modifiers == ModifierKeys.Shift);
        e.Handled = true;
    }

    // Player -> Name -> Type -> player, or the other way with Shift+Tab. A
    // Name that can't be typed is passed over. Another part of the list
    // comes in as the player does, at its own row; anywhere else comes in at
    // the player. With no title selected, or the list locked, Tab stays on
    // the player.
    private void MoveInNamingLoop(bool back)
    {
        var row  = TitleList.SelectedItem as NamingRow;
        var type = TypeBox(row);

        bool toName = false, toType = false;
        if (type is { IsKeyboardFocusWithin: true })
        {
            KeepHighlightedType(type);
            toName = back;
        }
        else if (TitleList.IsKeyboardFocusWithin && TitleList.CurrentCell.Column == NameColumn)
        {
            TitleList.CommitEdit(DataGridEditingUnit.Row, true);
            toType = !back;
        }
        else if (TitleList.IsKeyboardFocusWithin || PlayerFrame.IsFocused)
        {
            toName = !back;
            toType = true;
        }

        if (toName && EditName(row)) return;
        if (toType && type?.Focus() == true) return;
        FocusPlayer();
    }

    // Enter keeps a name and goes on to the row's Type, as Tab does. The
    // grid's own Enter moves to the row below, so the next Tab would work on
    // the wrong title. An Enter the episode picker used is already handled.
    private void TitleRow_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not DataGridRow { Item: NamingRow row }) return;
        e.Handled = true;
        if (e.OriginalSource is not TextBox) return;
        TitleList.CommitEdit(DataGridEditingUnit.Row, true);
        TypeBox(row)?.Focus();
    }

    // The row's Type box, or null with no row. A row scrolled out of view
    // has no controls until it is brought back.
    private ComboBox? TypeBox(NamingRow? row)
    {
        if (row == null) return null;
        TitleList.ScrollIntoView(row);
        TitleList.UpdateLayout();
        return TitleList.ItemContainerGenerator.ContainerFromItem(row) is { } container
            ? FindChild<ComboBox>(container)
            : null;
    }

    // Leaving an open Type list takes the line highlighted in it, as Enter
    // does; WPF would close it and drop the choice.
    private static void KeepHighlightedType(ComboBox type)
    {
        if (!type.IsDropDownOpen) return;
        if (Keyboard.FocusedElement is ComboBoxItem item)
            type.SelectedItem = type.ItemContainerGenerator.ItemFromContainer(item);
        type.IsDropDownOpen = false;
    }

    // Opens a row's Name cell for typing. False, with the focus left where it
    // is, with no row or a name that can't be typed (a main title's, or a
    // locked list).
    private bool EditName(NamingRow? row)
    {
        if (row is null or { IsNameLocked: true } || TitleList.IsReadOnly) return false;
        TitleList.SelectedItem = row;
        TitleList.CurrentCell  = new DataGridCellInfo(row, NameColumn);
        TitleList.Focus();
        return TitleList.BeginEdit();
    }

    // Gives the player the keys, if it has a disc to use them on.
    private void FocusPlayer()
    {
        PlayerFrame.Focus();
        _playerHasKeys = _playerDisc != null;
    }

    // ── Naming ───────────────────────────────────────────────────────

    // Clicking into a row's Type box selects the row, so the row being
    // worked on is the one highlighted.
    private void TitleRow_PreviewGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is DataGridRow row)
            row.IsSelected = true;
    }

    // A click in a Name cell selects its row and starts the edit straight
    // away; the DataGrid's own rule is a second click. The click is not
    // handled here, so it carries on into the text box and places the caret.
    private void NameCell_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGridCell { IsEditing: false } cell) return;

        cell.Focus();
        DataGridRow.GetRowContainingElement(cell).IsSelected = true;
        TitleList.BeginEdit(e);
    }

    // A name being typed only reaches its row when the edit ends (Enter, or
    // leaving the cell), which is what lets Esc undo it. So Apply is enabled
    // for the whole edit; Apply ends the edit first and then looks at the
    // rows. When an edit ends any other way, the button is set again once the
    // grid has written the value back.
    // The edit box gets the keys with the caret at the end of the name.
    private void TitleList_PreparingCellForEdit(object? sender, DataGridPreparingCellForEditEventArgs e)
    {
        ApplyButton.IsEnabled    = true;
        RipDiscButton.IsEnabled = false;

        // The editing template is laid out after this event, so the box is
        // looked for once it has been.
        var element = e.EditingElement;
        var row     = e.Row.Item as NamingRow;
        Dispatcher.InvokeAsync(() =>
        {
            if (FindChild<TextBox>(element) is not { } box) return;
            box.Focus();
            box.CaretIndex = box.Text.Length;
            if (row?.Type is { IsEpisode: true })
                OpenEpisodePicker(box, row);
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    // The episode picker under an Episode or Special row's Name box (Andy,
    // 2026-11-27): the show's episodes (or Specials) as "s01e03 - Title",
    // less those on other rows, narrowed to the lines containing what is
    // typed. Up and Down move through it; Enter or a click picks a line
    // into the box and keeps the edit. With text typed, the first line is
    // ready to pick. Text that is not picked stays as typed (it must be in
    // the s01e03 - Title form; Apply warns that it wasn't picked). Nothing
    // opens when there is nothing to offer, as on a show with no match.
    // Narrowed to one disc of a DVD order (TitleNaming.EpisodeChoices), the
    // list ends with "Show every season", which opens the whole list for
    // this row, for an episode the DVD order left out (Andy, 2026-12-09).
    private void OpenEpisodePicker(TextBox box, NamingRow row)
    {
        var narrowed = TitleNaming.DvdDiscFor(row, TitleRows) != null;
        var all      = TitleNaming.EpisodeChoices(row, TitleRows);
        if (all.Count == 0 && !narrowed) return;

        var list = new ListBox { MaxHeight = 280, Focusable = false, BorderThickness = new Thickness(0) };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        list.SetResourceReference(Control.BackgroundProperty, "PanelBg");
        list.SetResourceReference(Control.ForegroundProperty, "ForegroundColor");

        var border = new Border { BorderThickness = new Thickness(1), Child = list };
        border.SetResourceReference(Border.BorderBrushProperty, "BorderColor");
        border.SetResourceReference(Border.BackgroundProperty,  "PanelBg");

        var popup = new Popup
        {
            PlacementTarget = box,
            Placement       = PlacementMode.Bottom,
            // Closed here, not by WPF: with StaysOpen false the click that
            // starts the edit counts as a click outside and shuts it at once
            // (G-T2, 2026-11-27: the list only flashed).
            StaysOpen       = true,
            Width           = Math.Max(box.ActualWidth, 320),
            Child           = border,
        };

        // Opens on the whole list; typing narrows it. "Show every season"
        // stays at the end whatever is typed.
        void Show(bool narrow)
        {
            var text  = box.Text.Trim();
            var lines = narrow && text.Length > 0
                ? all.Where(l => l.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList()
                : all.ToList();
            var found = lines.Count;
            if (narrowed) lines.Add(ShowEverySeason);
            list.ItemsSource   = lines;
            list.SelectedIndex = narrow && text.Length > 0 && found > 0 ? 0 : -1;
            if (list.SelectedItem != null) list.ScrollIntoView(list.SelectedItem);
            popup.IsOpen = list.Items.Count > 0;
        }

        void Pick(string line)
        {
            if (line == ShowEverySeason)
            {
                narrowed = false;
                all      = TitleNaming.EpisodeChoices(row, TitleRows, everySeason: true);
                Show(narrow: true);
                return;
            }
            box.Text       = line;
            box.CaretIndex = line.Length;
            popup.IsOpen   = false;
        }

        void TextChanged(object s, TextChangedEventArgs a) => Show(narrow: true);

        void KeyDown(object s, KeyEventArgs a)
        {
            if (!popup.IsOpen) return;
            if (a.Key == Key.Down || a.Key == Key.Up)
            {
                var index = list.SelectedIndex + (a.Key == Key.Down ? 1 : -1);
                list.SelectedIndex = Math.Clamp(index, 0, list.Items.Count - 1);
                list.ScrollIntoView(list.SelectedItem);
                a.Handled = true;
            }
            else if (a.Key == Key.Enter && list.SelectedItem is string line)
            {
                Pick(line);   // not handled: TitleRow_KeyDown then keeps the edit,
                a.Handled = line == ShowEverySeason;   // except on "Show every season"
            }
        }

        // The list never takes focus, so the click is read here and the box
        // keeps the edit.
        list.PreviewMouseLeftButtonDown += (_, a) =>
        {
            if (ItemsControl.ContainerFromElement(list, (DependencyObject)a.OriginalSource) is not ListBoxItem item) return;
            a.Handled = true;
            var line = (string)item.Content;
            Pick(line);
            if (line != ShowEverySeason)
                TitleList.CommitEdit(DataGridEditingUnit.Row, true);
        };

        // The list goes with the box's focus: away to another control or app
        // closes it, back reopens it. The list itself never takes focus.
        void LostFocus(object s, KeyboardFocusChangedEventArgs a) => popup.IsOpen = false;
        void GotFocus(object s, KeyboardFocusChangedEventArgs a)  => Show(narrow: true);

        box.TextChanged         += TextChanged;
        box.PreviewKeyDown      += KeyDown;
        box.LostKeyboardFocus   += LostFocus;
        box.GotKeyboardFocus    += GotFocus;

        // Called when the edit ends, kept or not.
        _closeEpisodePicker = () =>
        {
            box.TextChanged       -= TextChanged;
            box.PreviewKeyDown    -= KeyDown;
            box.LostKeyboardFocus -= LostFocus;
            box.GotKeyboardFocus  -= GotFocus;
            popup.IsOpen = false;
        };
        Show(narrow: false);
    }

    private Action? _closeEpisodePicker;

    private const string ShowEverySeason = "Show every season";

    // A main title on an ordinary disc is named from the disc's name, so its
    // Name cell doesn't edit.
    private void TitleList_BeginningEdit(object? sender, DataGridBeginningEditEventArgs e)
    {
        if (e.Column == NameColumn && e.Row.Item is NamingRow { IsNameLocked: true })
            e.Cancel = true;
    }

    // The edit box's binding is explicit, so the typed name reaches the row
    // only here, when the edit is kept; Esc ends the edit without it.
    private void TitleList_CellEditEnding(object? sender, DataGridCellEditEndingEventArgs e)
    {
        _closeEpisodePicker?.Invoke();
        _closeEpisodePicker = null;
        if (e.EditAction == DataGridEditAction.Commit && e.Column == NameColumn)
            FindChild<TextBox>(e.EditingElement)?.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        Dispatcher.InvokeAsync(UpdatePanelButtons);
    }

    // The first T at or inside `element`: the text box in the Name cell's
    // editing template, or a row's Type box.
    private static T? FindChild<T>(DependencyObject element) where T : DependencyObject
    {
        if (element is T match) return match;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            if (FindChild<T>(VisualTreeHelper.GetChild(element, i)) is { } found)
                return found;
        return null;
    }

    private void TitleList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateMatchText();

    private void NamingRow_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NamingRow.HasChanges))
            UpdatePanelButtons();
        else if (e.PropertyName == nameof(NamingRow.Match))
            UpdateMatchText();
    }

    private void Identity_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DiscIdentity.HasChanges))
            UpdatePanelButtons();
        else if (e.PropertyName == nameof(DiscIdentity.NamingWaits))
            UpdateNamingLock();
        UpdateMatchText();
    }

    // Typing in the disc's name drops its match, its movie-or-TV choice, a
    // show's episode list and its season (or spanning seasons), which locks
    // naming until Find again: all were settled for the name as it was.
    private void DiscNameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressDiscHeader || _identity == null) return;
        _identity.Name     = DiscNameBox.Text.Trim();
        _identity.Match    = null;
        _identity.Kind     = null;
        _identity.Episodes = Array.Empty<TvEpisode>();
        _identity.Season   = null;
        _identity.SpansSeasons = false;
        _identity.DvdOrder     = Array.Empty<DvdPlace>();
        _identity.SeasonIsDvd  = false;
    }

    // The title list locks on a complete disc, while a job runs on it, and
    // while naming waits for Find (DiscIdentity.NamingWaits), with the
    // line saying why above it. An edit under way is kept before locking.
    private void UpdateNamingLock()
    {
        if (_selectedDisc is not { } disc || _identity is not { } identity) return;

        var waits  = disc.Complete || IsBusy(disc) ? null : identity.NamingWaits;
        var locked = disc.Complete || IsBusy(disc) || waits != null;
        if (locked && !TitleList.IsReadOnly)
            TitleList.CommitEdit(DataGridEditingUnit.Row, true);
        TitleList.IsReadOnly = locked;

        NamingWaitsText.Text       = waits ?? "";
        NamingWaitsText.Visibility = waits != null ? Visibility.Visible : Visibility.Collapsed;
    }

    // A disc with titles already saved as extras or editions can't be made
    // Multiple Titles: that disc takes main titles only.
    private void MultipleTitles_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressDiscHeader || _identity == null || _selectedDisc is not { } disc) return;

        var multiple = MultipleTitlesCheck.IsChecked == true;
        if (multiple)
        {
            var notMain = disc.Titles
                .Where(t => TitleType.SuffixOf(t.Name) != null || TitleNaming.EditionOf(t.Name) != null)
                .Select(t => t.Label)
                .ToList();
            if (notMain.Count > 0)
            {
                ShowMessage(
                    $"Titles {string.Join(", ", notMain)} are named as extras or editions. A Multiple Titles disc takes main titles only.",
                    "Multiple Titles", DialogIcon.Warning);
                _suppressDiscHeader = true;
                MultipleTitlesCheck.IsChecked = false;
                _suppressDiscHeader = false;
                return;
            }
        }

        TitleList.CommitEdit(DataGridEditingUnit.Row, true);
        _identity.Multiple = multiple;
        UpdateDiscHeader();
    }

    // Searches the first active lookup source (Preferences -> Rip; TMDB or
    // TheTVDB) and lets the user pick: movies and TV shows for whatever the
    // name box holds (the volume label until a name is typed), with the No
    // match line at the end; or on a Multiple Titles disc, movies for the
    // selected main title's name. While another source is active the list
    // offers "Search <it>", which searches that one next (Andy, 2026-12-08).
    // A disc (or Multiple Titles row) already matched searches its match's
    // source first; when that source is turned off, a box says so and Find
    // searches in Preferences' order (Andy, 2026-12-09).
    // A badly labelled disc just finds nothing useful; nothing is matched
    // until something is picked from a list (Andy, 2026-11-26). A show's
    // episodes come from the source it was picked from.
    private async void Find_Click(object sender, RoutedEventArgs e)
    {
        if (_identity is not { } identity || _selectedDisc is not { } disc) return;

        var sources = AppSettings.Instance.ActiveSources();
        if (sources.Count == 0)
        {
            ShowMessage(
                "No lookup source is set up. In Preferences → Rip, add a key for TMDB (themoviedb.org) or TheTVDB (thetvdb.com) and tick it.",
                "No Lookup Source", DialogIcon.Warning, WebLink.LookupKeys);
            return;
        }

        TitleList.CommitEdit(DataGridEditingUnit.Row, true);

        NamingRow? row = null;
        string query;
        if (identity.Multiple)
        {
            row = TitleList.SelectedItem as NamingRow;
            if (row?.Type != TitleType.MainTitle)
            {
                ShowMessage("Select a main title row to find its movie.", "Find", DialogIcon.Information);
                return;
            }
            query = TitleNaming.StripExtension(row.Name).Trim();
            if (query.Length == 0)
            {
                ShowMessage("Type the movie's name in its row first.", "Find", DialogIcon.Information);
                return;
            }
        }
        else
        {
            query = DiscNameBox.Text.Trim();
            if (query.Length == 0)
            {
                ShowMessage("Type the movie's name first.", "Find", DialogIcon.Information);
                return;
            }
        }

        // A match already made says which source to ask first.
        var matched = row != null ? row.Match : identity.Match;
        if (matched != null)
        {
            var own = sources.FindIndex(s => s.Source == matched.Source);
            if (own > 0)
            {
                var first = sources[own];
                sources.RemoveAt(own);
                sources.Insert(0, first);
            }
            else if (own < 0)
            {
                var name = row != null ? query : identity.ShownName;
                ShowMessage($"{name} was matched on {matched.SourceLabel}, which is turned off in Preferences → Rip. " +
                            $"Find will search {Lookup.Label(sources[0].Source)} instead.",
                            "Find", DialogIcon.Information);
            }
        }

        // Each source in turn, for as long as the user asks for the next.
        FindPick? pick = null;
        LookupSourceSetting? pickedFrom = null;
        for (int i = 0; i < sources.Count && pick == null; i++)
        {
            var source = sources[i];
            var label  = Lookup.Label(source.Source);
            var next   = i + 1 < sources.Count ? sources[i + 1].Source : (MatchSource?)null;

            List<LookupResult> results;
            FindButton.IsEnabled = false;
            StatusText.Text = $"Searching {label} for \"{query}\".";
            try
            {
                results = await Lookup.SearchAsync(source, query, moviesOnly: row != null);
            }
            catch (LookupException ex)
            {
                StatusText.Text = $"Find failed: {ex.Message}";
                ShowMessage(ex.Message, "Find", DialogIcon.Warning, KeyHelp(ex));
                return;
            }
            finally
            {
                UpdateDiscHeader();
            }

            // Another disc may have been opened while the search ran.
            if (!ReferenceEquals(_selectedDisc, disc)) return;

            // A row's search has no No match line: a main title with no match
            // is named from its typed name already. Its list opens empty only
            // to offer the next source. The disc's list always opens, even
            // empty, for its No match line.
            if (row != null && results.Count == 0 && next == null)
            {
                StatusText.Text = $"{label} has no movie matching \"{query}\".";
                ShowMessage($"{label} has no movie matching \"{query}\".", "Find", DialogIcon.Information);
                return;
            }

            StatusText.Text = $"{label} found {Count(results.Count, "match")} for \"{query}\".";
            pick = FindPickDialog.Show(Window.GetWindow(this), query, source.Source, results,
                                       offerNoMatch: row == null, next,
                                       row == null ? AppSettings.Instance.SpansSeasons : null, out var searchNext);
            if (pick == null && !searchNext) return;
            pickedFrom = source;
        }
        if (pick == null) return;

        if (row != null)
        {
            row.Match = pick.Match;
            StatusText.Text = $"Matched {MatchLabel(pick.Match!)} on {pick.Match!.SourceLabel}. Apply to save it.";
            return;
        }
        // A show's episodes are read now, every season's, from the source it
        // was picked from, and kept with the match. If they can't be read the
        // pick is not taken: a TV disc matched without its episode list could
        // not be named.
        // A TheTVDB show also has its DVD order read, when it has one (part 4,
        // Andy 2026-12-09): a collection kept disc by disc narrows by the
        // first pick; any other show's season is then chosen from its DVD
        // seasons.
        IReadOnlyList<TvEpisode> episodes = Array.Empty<TvEpisode>();
        IReadOnlyList<DvdPlace>  dvdOrder = Array.Empty<DvdPlace>();
        if (pick is { Kind: MediaKind.Tv, Match: { } show } && pickedFrom != null)
        {
            FindButton.IsEnabled = false;
            StatusText.Text = $"Reading the episodes of {MatchLabel(show)} from {show.SourceLabel}.";
            try
            {
                episodes = await Lookup.EpisodesAsync(pickedFrom, show.Id);
                dvdOrder = await Lookup.DvdOrderAsync(pickedFrom, show.Id);
            }
            catch (LookupException ex)
            {
                StatusText.Text = $"Find failed: {ex.Message}";
                ShowMessage($"The episodes of {MatchLabel(show)} could not be read, so it was not matched.\n\n{ex.Message}",
                            "Find", DialogIcon.Warning, KeyHelp(ex));
                return;
            }
            finally
            {
                UpdateDiscHeader();
            }
            if (!ReferenceEquals(_selectedDisc, disc)) return;
        }

        // A TV disc's season is asked now, from the show's seasons, or typed
        // with No match. Cancel takes nothing from this Find. Not for a show
        // whose discs span seasons (the box in Find's list).
        // A show with a DVD order offers its DVD seasons (Specials stay the
        // aired Specials).
        int? season = null;
        var seasonIsDvd = false;
        if (pick is { Kind: MediaKind.Tv, SpansSeasons: false })
        {
            var showLabel = pick.Match is { } shown ? MatchLabel(shown) : query;
            seasonIsDvd = dvdOrder.Count > 0;
            var seasons = seasonIsDvd
                ? dvdOrder.Select(p => p.Disc).Distinct()
                          .Concat(episodes.Any(ep => ep.Season == 0) ? new[] { 0 } : Array.Empty<int>()).ToList()
                : episodes.Select(ep => ep.Season).Distinct().ToList();
            season = FindPickDialog.ChooseSeason(Window.GetWindow(this), showLabel, seasons,
                                                 seasonIsDvd ? s => TitleNaming.DvdSeasonLabel(s, dvdOrder) : null);
            if (season is null || !ReferenceEquals(_selectedDisc, disc)) return;
        }

        // The box's answer goes on the list of shows spanning seasons now,
        // once the Find has gone through (Andy, 2026-12-09: it takes effect
        // on Pick, and nothing changes on Cancel).
        if (pick is { Kind: MediaKind.Tv, Match: { } picked } &&
            AppSettings.Instance.SetSpansSeasons(picked, pick.SpansSeasons))
            AppSettings.Instance.Save();

        identity.Match        = pick.Match;
        identity.Kind         = pick.Kind;
        identity.Episodes     = episodes;
        identity.Season       = season;
        identity.SpansSeasons = pick.SpansSeasons;
        identity.DvdOrder     = dvdOrder;
        identity.SeasonIsDvd  = seasonIsDvd && season > 0;
        var seasonText = TitleNaming.SeasonText(season, pick.SpansSeasons, identity.SeasonIsDvd) + DvdOrderText(dvdOrder);
        StatusText.Text = pick.Match is { } match
            ? $"Matched {MatchLabel(match)} ({KindLabel(pick.Kind)}) on {match.SourceLabel}" +
              (pick.Kind == MediaKind.Tv ? $", {EpisodeSummary(episodes)}" : "") + seasonText + ". Apply to save it."
            : $"No match, named as a {KindLabel(pick.Kind)}{seasonText}. Apply to save it.";
    }

    // "26 episodes in 2 seasons, 3 specials", for the status line and naming.log.
    private static string EpisodeSummary(IReadOnlyCollection<TvEpisode> episodes)
    {
        var regular  = episodes.Where(e => e.Season > 0).ToList();
        var seasons  = regular.Select(e => e.Season).Distinct().Count();
        var specials = episodes.Count - regular.Count;
        return $"{Count(regular.Count, "episode")} in {Count(seasons, "season")}" +
               (specials > 0 ? $", {Count(specials, "special")}" : "");
    }

    // ", DVD order on 26 discs" for the status line and naming.log; "" without one.
    private static string DvdOrderText(IReadOnlyCollection<DvdPlace> dvdOrder) =>
        dvdOrder.Count > 0 ? $", DVD order on {Count(dvdOrder.Select(p => p.Disc).Distinct().Count(), "disc")}" : "";

    private static string KindLabel(MediaKind kind) => kind == MediaKind.Tv ? "TV show" : "movie";

    private static string MatchLabel(MediaMatch match) =>
        match.Year.Length > 0 ? $"{match.Title} ({match.Year})" : match.Title;

    // The match beside the disc's name: the disc's, or on a Multiple Titles
    // disc the selected main title's. Nothing for a row of another type.
    private void UpdateMatchText()
    {
        if (_identity is not { } identity)
        {
            MatchText.Text = "";
            return;
        }

        MediaMatch? match;
        if (identity.Multiple)
        {
            if (TitleList.SelectedItem is not NamingRow { Type: var type } row || type != TitleType.MainTitle)
            {
                MatchText.Text = "";
                return;
            }
            match = row.Match;
        }
        else
        {
            var seasonText = identity.Kind == MediaKind.Tv
                ? TitleNaming.SeasonText(identity.Season, identity.SpansSeasons, identity.SeasonIsDvd) : "";
            MatchText.Text =
                identity.Match is { } discMatch
                    ? $"Matched: {MatchLabel(discMatch)} ({KindLabel(identity.Kind ?? MediaKind.Movie)}, {discMatch.SourceLabel}){seasonText}, {discMatch.ReadLabel}"
                : identity.Kind is { } kind ? $"No match, named as a {KindLabel(kind)}{seasonText}"
                : "Not matched";
            return;
        }
        MatchText.Text = match is null ? "Not matched" : $"Matched: {MatchLabel(match)} ({match.SourceLabel}), {match.ReadLabel}";
    }

    // What the header above the list allows: nothing on a complete disc.
    // On a Multiple Titles disc the disc's name gives way to a line saying
    // how each main title is named in its own row.
    private void UpdateDiscHeader()
    {
        var complete = _selectedDisc is { } disc && (disc.Complete || IsBusy(disc));
        var multiple = _identity?.Multiple == true;

        DiscNameBox.Visibility        = multiple ? Visibility.Collapsed : Visibility.Visible;
        MultipleTitlesHint.Visibility = multiple ? Visibility.Visible : Visibility.Collapsed;
        DiscNameBox.IsEnabled         = !complete;
        MultipleTitlesCheck.IsEnabled = !complete;
        FindButton.IsEnabled          = !complete;
        UpdateMatchText();
    }

    // Whether the listed disc has anything Apply would save.
    private bool HasChanges => TitleRows.Any(r => r.HasChanges) || _identity?.HasChanges == true;

    // Asked before the listed disc's titles are cleared: Stop, another disc,
    // another Backup folder, closing the app (Andy, 2026-12-27). True to go
    // ahead: nothing would be lost, or the user agreed to lose it. A name
    // still being typed counts.
    public bool MayDropChanges()
    {
        TitleList.CommitEdit(DataGridEditingUnit.Row, true);
        return !HasChanges ||
               Confirm($"{_selectedDisc?.Name} has changes that haven't been applied. They will be lost.",
                       "Changes Not Applied", "Discard", cancelIsDefault: true);
    }

    // Naming: Apply while there are changes, Rip Disc while there are none
    // and the disc has names saved by Apply (Andy, 2026-11-27: Rip Disc
    // stays off until Apply has been clicked). A complete disc: Edit, and
    // Rip Disc disabled. Both disabled while a job runs on the disc.
    // Before Find nothing can be saved; a TV pick can be saved (the disc's
    // match only) but not completed, since its titles can't be named yet.
    private void UpdatePanelButtons()
    {
        var complete = _selectedDisc?.Complete == true;
        var busy     = _selectedDisc is { } disc && IsBusy(disc);
        var changes  = HasChanges;
        var named    = _selectedDisc?.Titles.Any(t => t.Name.Length > 0) == true;
        var found    = _identity is { } id && (id.Kind != null || id.Multiple);
        var open     = _identity?.NamingWaits == null;

        ApplyButton.Content      = complete ? "Edit" : "Apply";
        ApplyButton.ToolTip      = complete ? null : "Alt+A";
        ApplyButton.IsEnabled    = !busy && (complete || (changes && found));
        RipDiscButton.IsEnabled = !busy && !complete && !changes && named && open;
    }

    // Saves every changed row's name and type, and the disc's name, match
    // and Multiple Titles box, to the disc's record, the way Remux and
    // Transcode save their settings file. A change to the disc's name or
    // match re-saves the main title and editions built from it. Every row
    // being saved is checked first, and the names across all rows; any
    // problem stops the whole Apply and lists them. One confirm covers the
    // lot.
    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDisc is not { } disc || _identity is not { } identity) return;

        // A running job rewrites this disc's record under the rows.
        if (IsBusy(disc))
        {
            StatusText.Text = $"{disc.Name} is busy. Apply once its job finishes.";
            return;
        }

        // On a complete disc the button reads Edit and reopens the disc.
        if (disc.Complete)
        {
            EditDisc(disc);
            return;
        }

        TitleList.CommitEdit(DataGridEditingUnit.Row, true);

        // Names given before the disc's kind was known that don't fit it are
        // cleared on a yes, or nothing is saved (Andy, 2026-11-27).
        var misfits = TitleNaming.MisfitNames(TitleRows);
        if (misfits.Count > 0 &&
            !ConfirmDialog.Show(Window.GetWindow(this),
                $"These titles were named before this disc was found as a {KindLabel(identity.Kind!.Value)}, " +
                $"and their names don't fit it:\n{string.Join("\n", misfits.Select(r => $"  title {r.Number}  {r.Title.Name}"))}\n\n" +
                "Clear their names? They won't be ripped until they are named again.",
                "Apply", "Clear names"))
            return;

        // Rows whose Type was set back to blank are cleared like misfits: the
        // title goes back to never named (Andy, 2026-12-09, plan item 12).
        var rows         = TitleRows.Except(misfits).ToList();
        var cleared      = rows.Where(r => r.Cleared).ToList();
        var clearing     = misfits.Concat(cleared).ToList();
        var changed      = rows.Where(r => !r.Cleared && TitleNaming.NeedsSave(r)).ToList();
        var discChanged  = identity.HasChanges;
        if (changed.Count == 0 && !discChanged && clearing.Count == 0) return;

        // A type with no name is refused on any row, saved or not (Andy,
        // 2026-12-09); those rows' other problems aren't listed twice.
        var problems = rows
            .Select(TitleNaming.MissingName)
            .OfType<string>()
            .Concat(changed
            .Where(r => TitleNaming.MissingName(r) == null)
            .Select(r => (Row: r, Problem: TitleNaming.Problem(r)))
            .Where(x => x.Problem != null)
            .Select(x => $"Title {x.Row.Number}: {x.Problem}"))
            .Concat(TitleNaming.Duplicates(rows))
            .Concat(TitleNaming.EpisodeProblems(rows))
            .ToList();
        if (problems.Count > 0)
        {
            ShowMessage(string.Join("\n", problems), "Cannot Apply", DialogIcon.Warning);
            return;
        }

        if (!OfferEpisodeFixes(changed, rows, identity)) return;

        var typed = TitleNaming.TypedEpisodes(
            changed.Where(r => r.Type is { IsEpisode: true })
                   .Select(r => (r.Number, TitleNaming.ParseEpisode(r.Name)!)),
            identity.Episodes);
        var message = (changed.Count > 0 ? $"Save {Count(changed.Count, "name")}?"
                       : clearing.Count > 0 ? "Clear the names?"
                       : "Save the disc's name?") +
                      (cleared.Count > 0
                          ? $"\n\nNames cleared, not ripped until named again: {string.Join(", ", cleared.Select(r => $"title {r.Number}"))}"
                          : "") +
                      (typed.Count > 0 ? $"\n\n{TypedEpisodesHeading}\n{string.Join("\n", typed)}" : "");
        if (!Confirm(message, "Apply", changed.Count == 0 && clearing.Count > 0 ? "Clear" : "Save")) return;

        // disc.json is written first. Only once it has saved do the rows
        // count as saved and naming.log get its lines; a failed save puts
        // the record back as it was and leaves every change showing.
        var before     = changed.Concat(clearing)
                                .Select(r => (r.Title, r.Title.Name, r.Title.MovieName, r.Title.Match, r.Title.Episode,
                                              r.Title.FileName, r.Title.FileBytes, r.Title.RipError)).ToList();
        var discBefore = (disc.DisplayName, disc.Match, disc.Kind, disc.Episodes, disc.Season, disc.SeasonIsDvd,
                          disc.SpansSeasons, disc.DvdOrder, disc.DvdDisc, disc.MultipleTitles);
        identity.SaveTo(disc);
        disc.DvdDisc = disc.SpansSeasons ? TitleNaming.DvdDiscOf(rows, disc.DvdOrder) : null;
        var lines = changed.Select(TitleNaming.SetName).ToList();
        // A cleared title's ripped file is left on disk; the record no
        // longer links to it (Andy, 2026-12-09).
        foreach (var row in clearing)
        {
            lines.Add($"title {row.Number} name cleared (was \"{row.Title.Name}\")" +
                      (row.Title.FileName is { } file ? $", file left on disk: {file}" : ""));
            row.Title.Name      = "";
            row.Title.MovieName = null;
            row.Title.Match     = null;
            row.Title.Episode   = null;
            row.Title.FileName  = null;
            row.Title.FileBytes = 0;
            row.Title.RipError  = null;
        }
        if (discChanged)
            lines.Insert(0, $"disc name \"{disc.DisplayName ?? disc.Name}\", " +
                            (disc.Match is { } m ? $"{m.SourceLabel} {MatchLabel(m)} id {m.Id}" : "no match") +
                            (disc.Kind is { } k ? $", {KindLabel(k)}" : "") +
                            (disc.Match != null && disc.Kind == MediaKind.Tv ? $", {EpisodeSummary(disc.Episodes)}" : "") +
                            TitleNaming.SeasonText(disc.Season, disc.SpansSeasons, disc.SeasonIsDvd) + DvdOrderText(disc.DvdOrder) +
                            (disc.DvdDisc is int dvdDisc ? $", DVD disc {dvdDisc}" : "") +
                            (disc.MultipleTitles ? ", multiple titles" : ""));
        // The DVD disc follows the picks, so it can change with the disc's
        // name already saved; then it gets a line of its own (S-T5).
        else if (disc.DvdDisc != discBefore.DvdDisc)
            lines.Insert(0, disc.DvdDisc is int dvdDiscNow ? $"DVD disc {dvdDiscNow}" : "DVD disc cleared");
        try
        {
            DiscStore.Save(_backupFolder, disc);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            foreach (var (title, name, movieName, match, episode, fileName, fileBytes, ripError) in before)
            {
                title.Name      = name;
                title.MovieName = movieName;
                title.Match     = match;
                title.Episode   = episode;
                title.FileName  = fileName;
                title.FileBytes = fileBytes;
                title.RipError  = ripError;
            }
            (disc.DisplayName, disc.Match, disc.Kind, disc.Episodes, disc.Season, disc.SeasonIsDvd,
             disc.SpansSeasons, disc.DvdOrder, disc.DvdDisc, disc.MultipleTitles) = discBefore;
            ShowMessage($"Nothing was saved: {ex.Message}", "Apply Failed", DialogIcon.Error);
            return;
        }

        foreach (var row in changed)
            row.Applied();
        foreach (var row in clearing)
        {
            row.Unnamed();
            row.RipChanged();
        }
        identity.Applied();
        StatusText.Text = changed.Count > 0 ? $"Saved {Count(changed.Count, "name")}."
                        : clearing.Count > 0 ? $"Cleared {Count(clearing.Count, "name")}."
                        : "Saved the disc's name.";
        WriteNamingLog(disc, lines);
        UpdateJobRow(disc);
        UpdatePanelButtons();
    }

    // "Did you mean": each episode being saved that was typed rather than
    // picked and has a suggestion (TitleNaming.Suggestion) is listed in
    // EpisodeFixDialog; a ticked line's text becomes the suggestion. False
    // for Cancel, which stops the Apply.
    private bool OfferEpisodeFixes(IReadOnlyList<NamingRow> changed, IReadOnlyList<NamingRow> rows, DiscIdentity identity)
    {
        var fixes = new List<(NamingRow Row, TvEpisode Suggested)>();
        foreach (var row in changed)
        {
            if (TitleNaming.RowEpisode(row) is not { } typed || identity.Episodes.Contains(typed)) continue;
            var taken = rows.Where(r => !ReferenceEquals(r, row))
                            .Select(TitleNaming.RowEpisode)
                            .Where(e => e != null)
                            .Select(e => (e!.Season, e.Episode))
                            .ToHashSet();
            if (TitleNaming.Suggestion(typed, identity.Episodes, taken) is { } suggested)
                fixes.Add((row, suggested));
        }
        if (fixes.Count == 0) return true;

        var ticked = EpisodeFixDialog.Show(Window.GetWindow(this),
            fixes.Select(f => new EpisodeFixDialog.Item(f.Row.Number, f.Row.Name, TitleNaming.EpisodeLabel(f.Suggested))).ToList());
        if (ticked == null) return false;

        for (int i = 0; i < fixes.Count; i++)
            if (ticked[i])
                fixes[i].Row.Name = TitleNaming.EpisodeLabel(fixes[i].Suggested);
        return true;
    }

    // Adds lines to the disc's naming.log once what they record has been
    // saved. The lines are written in the background (RipLog); a log that
    // can't be written undoes nothing, and the status line says so.
    private void WriteNamingLog(DiscRecord disc, IEnumerable<string> lines, string? backupFolder = null)
    {
        var log = NamingLog(disc, backupFolder ?? _backupFolder);
        foreach (var line in lines)
            log.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {line}");
    }

    // The disc's naming session, opened on its first line.
    private RipLogSession NamingLog(DiscRecord disc, string backupFolder)
    {
        var key = $"{backupFolder}|{disc.Name}";
        if (!_namingLogs.TryGetValue(key, out var log))
            _namingLogs[key] = log = RipLog.Open(backupFolder, disc.Name, RipLogKind.Naming, output: null);
        return log;
    }

    private void CloseNamingLog(DiscRecord disc)
    {
        var key = $"{_backupFolder}|{disc.Name}";
        if (!_namingLogs.Remove(key, out var log)) return;
        log.Dispose();
    }

    private void CloseNamingLogs()
    {
        foreach (var log in _namingLogs.Values) log.Dispose();
        _namingLogs.Clear();
    }

    // After naming, the disc's row shows its new counts and next step.
    private void UpdateJobRow(DiscRecord disc, string? backupFolder = null)
    {
        if (FindJob(disc.Name, backupFolder ?? _backupFolder) is not { } job) return;
        job.Status = RecordCounts(disc);
        job.Step   = NextStep(disc);
    }

    // Rip Disc (Complete until 2026-12-01) finishes the disc: it rips every named title not yet ripped
    // (MakeMkvRip), each under its Plex name in its movie folder under the
    // Output folder, then marks the disc complete. When target files
    // already exist, a box listing them asks first (Continue / Cancel, as
    // the Run window's overwrite box does); then one confirm covers the rip
    // (Andy, 2026-12-01: two boxes, the overwrite first - one box holding
    // both was too busy). The rip
    // runs as the disc's job, so the row shows its progress and its Cancel
    // stops it, and the title list is locked while it runs. A title that
    // fails is rejected and the rest go ahead; the disc is marked complete
    // only once every named title has ripped. The result goes on the status
    // line; a failure also turns the row red with View log
    // (ShowCompleteMessages). With nothing left to rip,
    // Rip Disc only marks the disc complete. A disc with no names saved is
    // refused, and so is one whose naming waits for Find. The confirm lists what has no match (warn, don't block:
    // Andy, 2026-11-23). Up to Preferences' Discs ripped at once rip
    // together, each its titles one at a time; past that the row reads
    // Queued and the rip starts by itself when a disc ahead finishes
    // (RipQueue, Andy 2026-12-01). Cancel on a queued disc takes it out of
    // line with nothing ripped; the status line says so.
    // The file a title becomes, as far as it is known before the rip: a
    // labelled title's label from MakeMKV's video size for it (TitleRecord.
    // VideoSize), which a record from before 2026-12-22 lacks; null then.
    private static string? ExpectedFile(RipItem item) =>
        !item.Labelled ? item.Target
        : ResolutionLabel.For(item.Title.VideoSize ?? "") is { Length: > 0 } label ? TitleNaming.WithLabel(item.Target, label)
        : null;

    private async void RipDisc_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDisc is not { } disc) return;

        if (!disc.Titles.Any(t => t.Name.Length > 0))
        {
            ShowMessage("Name at least one title and Apply before Rip Disc.", "Rip Disc", DialogIcon.Information);
            return;
        }

        if (_identity?.NamingWaits is { } waits)
        {
            ShowMessage(waits, "Rip Disc", DialogIcon.Information);
            return;
        }

        if (FindJob(disc.Name, _backupFolder) is not { } job) return;
        if (job.IsRunning)
        {
            StatusText.Text = $"{disc.Name} is busy. Rip it once its job finishes.";
            return;
        }

        var toRip = InDiscOrder(TitleNaming.NamedNotRipped(disc));

        // Checked before any other setting is read: the box can open
        // Preferences, where the move to Completed\ can be changed. Marking a
        // disc with nothing left to rip needs no MakeMKV.
        if (toRip.Count > 0 && !ToolsReady("Rip Disc", Tool.MakeMkv, Tool.MkvMerge)) return;
        var makeMkv  = AppSettings.Instance.MakeMKV_Path;
        var mkvMerge = AppSettings.Instance.MKVMerge_Path;
        var moveIso = !AppSettings.Instance.DisableMoveCompleted &&
                      DiscStore.BackupExists(DiscStore.IsoPath(_backupFolder, disc.Name));

        // An older backup of the disc already in Completed\ (the disc was
        // backed up again after it was completed) is replaced only on a Yes,
        // asked here rather than after a long rip.
        if (moveIso && DiscStore.BackupExists(DiscStore.CompletedPath(_backupFolder, disc.Name)) &&
            !Confirm($"An older backup of {disc.Name} is already in Completed. Replace it?", "Rip Disc", "Continue", cancelIsDefault: true))
        {
            StatusText.Text = $"{disc.Name} was not completed.";
            return;
        }
        if (toRip.Count == 0)
        {
            if (moveIso &&
                !ConfirmDialog.Show(Window.GetWindow(this), $"Mark {disc.Name} complete? Its ISO will be moved to Completed.", "Rip Disc",
                                    cancelIsDefault: true))
                return;
            if (await MarkCompleteAsync(disc, _backupFolder, moveIso))
            {
                if (!moveIso) job.ShowResult("Complete");
                StatusText.Text = $"{disc.Name} complete." + (moveIso ? " ISO was moved to Completed." : "");
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(_output) || !Directory.Exists(_output))
        {
            ShowMessage("Choose an Output Directory to rip into first.", "Rip Disc", DialogIcon.Warning);
            return;
        }

        var backupFolder = _backupFolder;
        var output       = _output;
        var backup       = DiscStore.IsoPath(backupFolder, disc.Name);
        if (!DiscStore.BackupExists(backup))
        {
            ShowMessage($"{disc.Name} has no backup to rip: {backup} was not found.", "Rip Disc", DialogIcon.Warning);
            return;
        }

        var noFolder = toRip.Where(t => TitleNaming.TargetFolder(t, disc).Length == 0).ToList();
        if (noFolder.Count > 0)
        {
            var tvExtras = disc.Kind == MediaKind.Tv && BaseNameOf(disc).Length > 0;
            ShowMessage(
                $"Titles {string.Join(", ", noFolder.Select(t => t.Label))} have no folder to rip into. " +
                (tvExtras
                    ? "A TV disc's extras go in its season's folder: Find the show again to choose the season, and Apply."
                    : "Type the name above the title list, or Find it, and Apply."),
                "Rip Disc", DialogIcon.Warning);
            return;
        }

        var items = ItemsToRip(toRip, disc, output);

        // Every title but an extra is asked about here when its file is
        // already there; an extra keeps the better copy when it is put in
        // place (MakeMkvRip, Andy 2026-12-22). A labelled title's file is
        // known here from MakeMKV's video size for it; on a record from
        // before that was kept it isn't, and a file found there once it is
        // ripped is kept (MakeMkvRip). Listed as Remux and Transcode list
        // theirs (FileListing), each by its folder under the Output folder
        // and its file name.
        var asked = items
            .Where(i => TitleType.SuffixOf(i.Title.Name) == null)
            .Select(i => (Item: i, Expected: ExpectedFile(i)))
            .Where(x => x.Expected != null && File.Exists(x.Expected))
            .ToList();
        var existing = asked.Select(x => (Path.GetRelativePath(output, Path.GetDirectoryName(x.Expected!)!),
                                          Path.GetFileName(x.Expected!)))
                            .ToList();
        if (existing.Count > 0 &&
            !Confirm((existing.Count == 1 ? "1 file already exists." : $"{existing.Count} files already exist.") +
                     $" Overwrite?\n\n{FileListing.Lines(existing)}",
                     "Rip Disc", "Continue", cancelIsDefault: true))
            return;
        var confirmed = asked.ToDictionary(x => x.Item.Title.Label, x => x.Expected);
        items = items.Select(i => i with { Confirmed = confirmed.GetValueOrDefault(i.Title.Label) }).ToList();

        var folders = items.Select(i => Path.GetDirectoryName(i.Target)!)
                           .Distinct(StringComparer.OrdinalIgnoreCase)
                           .ToList();
        var unmatched = UnmatchedMovies(disc, toRip);
        var typed = TitleNaming.TypedEpisodes(
            toRip.Where(t => t.Episode != null).Select(t => (t.Label, t.Episode!)), disc.Episodes);
        var waiting  = items.Count(i => MakeMkvRip.IsWaiting(i.Title));
        var question = $"Rip {Count(items.Count, "title")}{(waiting > 0 ? $" ({waiting} ripped already)" : "")} into:\n{string.Join("\n", folders)}\n\n" +
                       $"and mark {disc.Name} complete?" +
                       (moveIso ? " Its ISO will be moved to Completed." : "") +
                       (unmatched.Count > 0
                           ? "\n\nNo match picked, so named from the typed name with no year or id:\n" +
                             string.Join("\n", unmatched)
                           : "") +
                       (typed.Count > 0 ? $"\n\n{TypedEpisodesHeading}\n{string.Join("\n", typed)}" : "");
        if (!Confirm(question, "Rip Disc", "Confirm", cancelIsDefault: true)) return;

        await RipAsync(disc, job, items, new TrackedJob
        {
            Kind      = TrackedKind.Rip,
            Input     = backupFolder,
            Output    = output,
            Disc      = disc.Name,
            Overwrite = items.Select(i => i.Confirmed).OfType<string>().ToList(),
            MoveIso   = moveIso,
            Items     = items.Select(i => new TrackedItem
            {
                Name   = i.Title.Label,
                Status = MakeMkvRip.IsWaiting(i.Title) ? TrackedStatus.Done : TrackedStatus.Waiting,
            }).ToList(),
        });
    }

    private static List<TitleRecord> InDiscOrder(IEnumerable<TitleRecord> titles) =>
        titles.OrderBy(t => t.Number).ThenBy(t => t.Part).ToList();

    private static List<RipItem> ItemsToRip(IEnumerable<TitleRecord> titles, DiscRecord disc, string output) =>
        InDiscOrder(titles)
            .Select(t => new RipItem(t, Path.Combine(output, TitleNaming.TargetFolder(t, disc), t.Name + ".mkv"),
                                     TitleNaming.IsLabelled(t, disc), null))
            .ToList();

    // Rips the items, then marks the disc complete. tracked: the rip on the
    // job tracker, with its folders and answers; a continued one is there
    // already, and its count takes in the titles done before.
    private async Task RipAsync(DiscRecord disc, RipJob job, List<RipItem> items, TrackedJob tracked)
    {
        var (backupFolder, output, moveIso) = (tracked.Input, tracked.Output, tracked.MoveIso);
        var backup   = DiscStore.IsoPath(backupFolder, disc.Name);
        var makeMkv  = AppSettings.Instance.MakeMKV_Path;
        var mkvMerge = AppSettings.Instance.MKVMerge_Path;
        JobTracker.Begin(tracked);

        // The rip's lines go to the disc's rip.log and, under their own
        // header, its output.
        using var log = RipLog.Open(backupFolder, disc.Name, RipLogKind.Rip, job.Output);

        // The rip clears the disc's titles, as Stop does (Andy, 2026-12-01);
        // clicking its row lists them again, locked, to watch the rip.
        if (ReferenceEquals(_selectedDisc, disc))
        {
            ClearTitles(SelectDiscText);
            JobList.SelectedItem = null;
        }
        else if (ReferenceEquals(_playerDisc, disc))
        {
            ClosePlayer();
        }
        await _playerClosing;

        job.Begin();
        job.Status = "Queued";
        UpdateForJob(disc);

        // Created here, on the UI thread, so its callbacks come back to it.
        var progress = new Progress<RipProgress>(p =>
        {
            if (job.IsRunning)
                job.Status = p.Fraction is { } done ? $"({p.Index}/{p.Count}) ripping {done:P0}" : $"({p.Index}/{p.Count}) opening";
        });

        // After each title (MakeMkvRip calls it one at a time): the record is
        // saved, and the title's row (if the disc is still listed) shows
        // green or red. One waiting in Ripping\ is Done even when it couldn't
        // be moved, so the next start doesn't delete it (InterruptedJobs).
        void TitleDone(TitleRecord title)
        {
            DiscStore.Save(backupFolder, disc);
            JobTracker.Set(tracked, title.Label, title.RipError == null || title.WaitingFile != null ? TrackedStatus.Done : TrackedStatus.Failed);
            Dispatcher.BeginInvoke(() =>
                TitleRows.FirstOrDefault(r => ReferenceEquals(r.Title, title))?.RipChanged());
        }

        try
        {
            await _ripQueue.EnterAsync(job.Token);
        }
        catch (OperationCanceledException)
        {
            job.Finish("Cancelled.", false);
            job.ShowResult("Taken out of queue");
            UpdateForJob(disc);
            StatusText.Text = $"{disc.Name} was taken out of the queue. Nothing was ripped.";
            JobTracker.End(tracked);
            return;
        }

        var cancelled = false;
        string? error = null;
        _busyIsos.Add(backup);
        job.Status = $"(1/{items.Count}) opening";
        try
        {
            await Task.Run(() => MakeMkvRip.RunAsync(makeMkv, mkvMerge, disc, backup, output, log, items,
                progress, (title, folder) => JobTracker.Set(tracked, title.Label, TrackedStatus.Running, [folder]),
                TitleDone, job.Token));
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
        }
        finally
        {
            _busyIsos.Remove(backup);
            _ripQueue.Release();
        }
        try
        {
            await FinishRipAsync(disc, job, items, tracked, log, cancelled, error);
        }
        finally
        {
            JobTracker.End(tracked);
        }
    }

    // Says how a rip ended, and marks a disc whose titles all ripped complete.
    private async Task FinishRipAsync(DiscRecord disc, RipJob job, List<RipItem> items, TrackedJob tracked,
                                      RipLogSession log, bool cancelled, string? error)
    {
        var moveIso = tracked.MoveIso;

        // A cancelled rip's titles are still waiting in Ripping\.
        var ripped = items.Where(i => i.Title.RipError == null && (i.Title.FileName ?? i.Title.WaitingFile) != null).ToList();
        var failed = items.Where(i => i.Title.RipError != null).ToList();

        if (cancelled)
        {
            job.Finish("Cancelled.", false);
            job.ShowResult($"Cancelled: {ripped.Count} of {items.Count} ripped" + (ripped.Count > 0 ? ", waiting in Ripping" : ""));
            UpdateForJob(disc);
            ReportComplete($"The rip of {disc.Name} was cancelled. {ripped.Count} of {items.Count} titles ripped." +
                           (ripped.Count > 0 ? " Rip Disc again rips the rest and moves them all into place." : ""));
            return;
        }
        if (error != null)
        {
            log.WriteLine();
            log.WriteLine($"Failed: {error}");
            job.Fail(error);
            UpdateForJob(disc);
            StatusText.Text = $"{disc.Name}: Rip failed: {error}";
            return;
        }
        if (failed.Count > 0)
        {
            job.Fail($"{ripped.Count} of {items.Count} ripped, {failed.Count} failed");
            UpdateForJob(disc);
            StatusText.Text = $"{disc.Name} is not complete: {failed.Count} of {items.Count} titles failed " +
                              $"({job.FailureLinkText} on its row has why). Rip Disc again rips only the titles not yet ripped.";
            return;
        }

        job.Finish(RecordCounts(disc), false);
        UpdateForJob(disc);
        if (!await MarkCompleteAsync(disc, tracked.Input, moveIso)) return;
        // A moved disc has left the list; one left in place keeps the result.
        if (!moveIso) job.ShowResult($"Complete: {ripped.Count} of {items.Count} ripped");
        ReportComplete($"{disc.Name} complete, {Count(ripped.Count, "title")} ripped." +
                       (moveIso ? " ISO was moved to Completed." : ""));
    }

    // The end of a Rip Disc that finished or was cancelled: on the status
    // line, and in a box only with ShowCompleteMessages.
    private void ReportComplete(string text)
    {
        StatusText.Text = text;
        if (ShowCompleteMessages)
            ShowMessage(text, "Rip Disc", DialogIcon.Information);
    }

    // The movies Rip Disc is about to rip with no match, one line each:
    // on an ordinary disc the disc's own name, on a Multiple Titles disc
    // each main title.
    private const string TypedEpisodesHeading = "Typed, not picked from the show's episode list:";

    private static string BaseNameOf(DiscRecord disc) => TitleNaming.BaseName(disc.DisplayName ?? "", disc.Match, disc.Kind);

    private static List<string> UnmatchedMovies(DiscRecord disc, IEnumerable<TitleRecord> toRip) =>
        disc.MultipleTitles
            ? toRip.Where(t => t.Match == null).Select(t => $"  title {t.Label}  {t.Name}").ToList()
            : disc.Match == null ? new List<string> { $"  {disc.DisplayName ?? disc.Name}" } : new List<string>();

    // Marks the disc complete. Its backup moves from ISO\ to Completed\
    // first, the way Remux moves a finished folder, when `moveIso`; the move
    // comes before the mark, so a move that fails changes nothing. A moved
    // disc's row leaves the disc list, as a finished Remux folder leaves the
    // folder list, and its titles are cleared from below, as if no disc had
    // been loaded yet (Andy, 2026-11-26). Unmoved (the move turned off in
    // Preferences), the row stays, marked complete, with its titles listed.
    // False, after saying why, when it could not be done.
    // backupFolder: the disc's, which may not be the one listed by the time
    // its rip ends.
    private async Task<bool> MarkCompleteAsync(DiscRecord disc, string backupFolder, bool moveIso)
    {
        var iso       = DiscStore.IsoPath(backupFolder, disc.Name);
        var completed = DiscStore.CompletedPath(backupFolder, disc.Name);
        if (moveIso)
        {
            if (ReferenceEquals(_playerDisc, disc)) ClosePlayer();
            await _playerClosing;
        }
        // The row reads "Moving ISO to Completed" for at least MoveShownFor
        // before the disc leaves the list: on a fast drive the move is
        // instant and the disc would just vanish (Andy, 2026-12-01).
        var job       = FindJob(disc.Name, backupFolder);
        var moveShown = Stopwatch.StartNew();
        if (moveIso)
        {
            job?.ShowResult("Moving ISO to Completed");
            try
            {
                // RipDisc_Click asked before reaching here when one was there.
                DiscStore.DeleteBackup(completed);
                DiscStore.MoveBackup(iso, completed);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                FailComplete(disc, backupFolder, $"its ISO could not be moved: {ex.Message}");
                return false;
            }
        }

        // A record that can't be saved puts the ISO back, so the disc is
        // left exactly as it was.
        disc.Complete = true;
        try
        {
            DiscStore.Save(backupFolder, disc);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            disc.Complete = false;
            var undo = "";
            if (moveIso)
            {
                try
                {
                    DiscStore.MoveBackup(completed, iso);
                }
                catch (Exception moveEx) when (moveEx is IOException or UnauthorizedAccessException)
                {
                    undo = $" Its ISO could not be moved back from {completed}: {moveEx.Message}";
                }
            }
            FailComplete(disc, backupFolder, $"its record could not be saved: {ex.Message}{undo}");
            return false;
        }

        var completeLines = moveIso
            ? new[] { $"ISO moved: {iso} -> {completed}", "marked complete" }
            : new[] { "marked complete" };
        WriteNamingLog(disc, completeLines, backupFolder);

        // Complete ends the disc's output: the old one gets the Complete
        // step as its last lines, and the disc starts a new one. A window
        // showing the old one keeps it until it is closed (Andy, 2026-12-04).
        if (job != null)
        {
            job.Output.Add(RipLog.HeaderLine("Complete"));
            foreach (var line in completeLines) job.Output.Add(line);
            job.NewOutput();
        }

        if (moveIso)
        {
            var left = MoveShownFor - moveShown.Elapsed;
            if (left > TimeSpan.Zero) await Task.Delay(left);
            if (job != null) Jobs.Remove(job);
            if (ReferenceEquals(_selectedDisc, disc)) ClearTitles(SelectDiscText);
            return true;
        }
        UpdateJobRow(disc, backupFolder);
        UpdateForJob(disc);
        return true;
    }

    // A disc that could not be marked complete: the reason goes to its
    // naming.log, beside the "marked complete" lines, and its row turns red.
    private void FailComplete(DiscRecord disc, string backupFolder, string reason)
    {
        WriteNamingLog(disc, new[] { $"not marked complete: {reason}" }, backupFolder);
        FindJob(disc.Name, backupFolder)?.Fail($"Not marked complete: {reason}");
        StatusText.Text = $"{disc.Name} was not marked complete: {reason}";
    }

    // The disc's title list, if listed, after its job started or stopped or
    // it was marked complete: a disc with a running job, or a complete one,
    // can't be named.
    private void UpdateForJob(DiscRecord disc)
    {
        if (!ReferenceEquals(_selectedDisc, disc)) return;
        UpdateNamingLock();
        UpdateDiscHeader();
        UpdatePanelButtons();
    }

    // Called when Preferences closes: a raised Discs ripped at once starts
    // the discs queued behind the old limit.
    public void StartQueuedRips() => _ripQueue.Advance();

    // A job (info or rip, queued or running) is on the disc.
    private bool IsBusy(DiscRecord disc) => FindJob(disc.Name, _backupFolder) is { IsRunning: true };

    // Edit on a complete disc: back to Naming, with the titles editable. A
    // complete disc is listed only while its backup is in ISO\ (the move
    // turned off, or the ISO moved back by hand), so there is nothing to move.
    private void EditDisc(DiscRecord disc)
    {
        try
        {
            disc.Complete = false;
            DiscStore.Save(_backupFolder, disc);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            disc.Complete = true;
            ShowMessage(ex.Message, "Edit Failed", DialogIcon.Error);
            return;
        }

        UpdateNamingLock();
        UpdateDiscHeader();
        StatusText.Text = $"{disc.Name} is open for editing.";
        WriteNamingLog(disc, new[] { "reopened for editing" });
        UpdateJobRow(disc);
        UpdatePanelButtons();
    }

    // ── Player ───────────────────────────────────────────────────────

    // Plays the disc's backup: an .iso for a DVD, a BDMV folder for a
    // Blu-ray. Whatever was playing is closed first, and VLC is opened only
    // once that close has finished. A disc without a record or a backup says
    // so in the player panel.
    private async Task PlayDiscAsync(RipJob job)
    {
        ClosePlayer();
        var ticket = ++_playTicket;

        var disc = _records.FirstOrDefault(d => d.Name.Equals(job.Disc, StringComparison.OrdinalIgnoreCase));
        if (disc == null) return;

        var backup = DiscStore.IsoPath(job.BackupFolder, job.Disc);
        if (!DiscStore.BackupExists(backup))
        {
            ShowPlayerPlaceholder($"{job.Disc} has no backup to play: {backup} was not found.");
            return;
        }

        try
        {
            // VLC fixes whether it logs its debug messages when it starts, so
            // a player made before verbose Rip logging was switched on or off
            // is replaced, once the disc before has finished stopping.
            if (_player is { } old && old.DebugLogs != RipLog.Verbose)
            {
                await _playerClosing;
                if (ticket != _playTicket) return;
                PlayerVideo.MediaPlayer = null;
                old.Dispose();
                _player = null;
            }
            _player ??= CreatePlayer();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException
                                      or LibVLCSharp.Shared.VLCException)
        {
            ShowPlayerPlaceholder($"The player could not start: {ex.Message}");
            return;
        }

        // The cover goes black and stays up until VLC is playing
        // (OnPlayerStarted): before then the panel's window is empty. The
        // frame behind the video goes black too: the panel's native window
        // paints no background of its own, so the frame shows through
        // wherever VLC draws nothing (letterbox bands, start-up). Black from
        // here on matches VLC's own picture, so nothing changes colour.
        ShowPlayerPlaceholder($"Loading {job.Disc}...");
        PlayerCover.Background = Brushes.Black;
        PlayerFrame.Background = Brushes.Black;

        // The disc before is still stopping; VLC opens this one after.
        await _playerClosing;
        if (ticket != _playTicket) return;

        _playerDisc = disc;
        _playerJob  = job;
        _playerLog  = RipLog.Open(job.BackupFolder, job.Disc, RipLogKind.Player, job.Output);
        _vlcLog     = _player.DebugLogs ? RipLog.Open(job.BackupFolder, job.Disc, RipLogKind.Vlc, output: null) : null;
        WritePlayerLog($"opened {backup}");
        job.IsPlaying = true;
        _player.Open(backup, CheckedPlaylists(disc));
        FocusPlayer();
    }

    private DiscPlayer CreatePlayer()
    {
        var player = new DiscPlayer(debugLogs: RipLog.Verbose);
        // Debug lines (every key, title and chapter change) only with
        // verbose logging; Info lines always.
        player.Message      += (level, text) =>
        {
            if (level == MessageLevel.Debug && _playerLog is not { Verbose: true }) return;
            WritePlayerLog($"{level,-5} {text}");
        };
        player.VlcLog       += line => _vlcLog?.WriteLine(line);
        player.BackOnMenu   += ShowPlayed;
        player.Failed       += PlayerFailed;
        player.TitlesListed += OnPlayerStarted;
        player.JavaMissing  += OnJavaMissing;
        player.ProgramFailed += OnDiscProgramFailed;
        PlayerVideo.MediaPlayer = player.MediaPlayer;
        return player;
    }

    // VLC lists the disc's titles once it is playing (DiscPlayer raises
    // TitlesListed from VLC's Playing event), so this is the point where its
    // video window exists. VLC opens that window at the video's own size and
    // only fills the panel when the panel is next resized, which a second
    // disc in the same panel never gets; until then the panel's window shows
    // around it. So it is sized to the panel here, then uncovered.
    private void OnPlayerStarted(int titles)
    {
        if (_playerJob == null) return;
        _playerJob.IsStarting = false;
        if (_player != null) VideoWindow.FillParent(_player.MediaPlayer.Hwnd);
        PlayerCover.Visibility = Visibility.Collapsed;
    }

    // Tells the user why the disc shows no menus. Shown once the player has
    // finished with the log line that said so, and not for a disc closed
    // since.
    private void OnJavaMissing()
    {
        WritePlayerLog("Java not found: the disc plays without its menus");
        var ticket = _playTicket;
        Dispatcher.BeginInvoke(() =>
        {
            if (ticket == _playTicket && _playerDisc != null) JavaRuntime.ShowMissing(Window.GetWindow(this));
        });
    }

    // The disc's own program failed and the player sent it to its menu, or couldn't (Andy, 2026-12-22:
    // a box, as this is more serious than the failures the rows show: the player stops responding with
    // nothing on screen saying why). The box comes after the event, as JavaMissing's does.
    private void OnDiscProgramFailed(ProgramFailure outcome, string detail)
    {
        var ticket = _playTicket;
        Dispatcher.BeginInvoke(() =>
        {
            if (ticket != _playTicket || _playerJob is not { } job) return;
            var what = outcome switch
            {
                ProgramFailure.Returned    => "so the app sent the disc back to its main menu.",
                ProgramFailure.MenuBlocked => "and the app asked the disc to go back to its main menu, but the disc blocked that. Stop the disc and load it again.",
                _                          => "again after being sent back to its menu, so it was not sent again. Stop the disc and load it again.",
            };
            var logs = !RipLog.Enabled
                ? "Write Log Files is off, so nothing was logged."
                : $"Details are in player.log{(_playerLog is { Verbose: true } ? " and bd_debug.log (written when the disc is closed)" : "")} in {RipLog.Folder(job.BackupFolder, job.Disc)}.";
            ShowMessage($"The disc's own program failed (an application exception), {what}" +
                        (detail.Length > 0 ? $"\n\n{detail}" : "") + $"\n\n{logs}",
                        "Player", DialogIcon.Warning);
        });
    }

    // Stops the disc and empties the panel. Safe with nothing playing. The
    // panel empties at once; VLC finishes stopping in _playerClosing.
    // With verbose logging, libbluray's lines for the disc are copied into
    // its bd_debug.log once VLC has stopped.
    // A Load Disc still waiting for the disc before to stop opens nothing
    // once the player is closed: the close moves the ticket on, whatever
    // closed it (Cancel, Rip Disc, a mode switch).
    private void ClosePlayer()
    {
        ++_playTicket;
        if (_playerDisc != null) WritePlayerLog("closed");
        var bdLogTo = _playerJob is { } playing && _playerLog is { Verbose: true }
            ? (playing.BackupFolder, playing.Disc)
            : ((string, string)?)null;
        if (_player is { } player)
            _playerClosing = CloseAfter(_playerClosing, player, bdLogTo);
        _playerHasKeys = false;
        if (_playerJob != null)
        {
            _playerJob.IsStarting = false;
            _playerJob.IsPlaying  = false;
        }
        _playerDisc = null;
        _playerJob  = null;
        _playerLog?.Dispose();
        _playerLog = null;
        _vlcLog?.Dispose();
        _vlcLog = null;
        ShowPlayerPlaceholder(NoDiscPlayingText);
    }

    private static async Task CloseAfter(Task previous, DiscPlayer player, (string BackupFolder, string Disc)? bdLogTo)
    {
        await previous;
        var bdText = await player.CloseAsync();
        if (bdLogTo is { } to)
            RipLog.AppendBlock(to.BackupFolder, to.Disc, RipLogKind.BdDebug, bdText);
    }

    // Whether VLC is still held, so the app must release it before closing.
    public bool HasPlayer => _player != null;

    // Releases VLC when the app closes. Disposing a player with a disc loaded
    // stops it on the calling thread, and a stop on the UI thread can wait
    // forever on VLC's video window (DiscPlayer.CloseAsync). So the disc is
    // closed the usual way first, with the stop on a worker thread, and the
    // player is disposed only once VLC has stopped.
    public async Task ReleasePlayerAsync()
    {
        ClosePlayer();
        await _playerClosing;
        if (_player == null) return;
        PlayerVideo.MediaPlayer = null;
        _player.Dispose();
        _player = null;
    }

    // The cover and the frame in the panel colour, with a message. PlayDisc
    // turns both black while a disc is loaded.
    private void ShowPlayerPlaceholder(string text)
    {
        PlayerPlaceholder.Text = text;
        PlayerCover.SetResourceReference(Border.BackgroundProperty, "PanelBg");
        PlayerFrame.SetResourceReference(Border.BackgroundProperty, "PanelBg");
        PlayerCover.Visibility = Visibility.Visible;
    }

    // The disc's player.log session (RipLog), and its output. Written in
    // the background, so the player never waits on the disk.
    private void WritePlayerLog(string line) =>
        _playerLog?.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {line}");

    // Click the player to give it the keys. The click lands on the overlay
    // VideoView keeps above VLC's own window, so both it and the frame
    // around it hand focus to the frame.
    // A click while the player already has the keys does nothing on the
    // disc (mouse input is off), so it says how to drive it instead.
    private void Player_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Window.GetWindow(this)?.Activate();
        PlayerFrame.Focus();

        if (_playerDisc == null) return;
        if (_playerHasKeys)
            ShowMessage(KeyboardOnlyText, "Player", DialogIcon.Information);
        _playerHasKeys = true;
    }

    // The keys go only when focus lands on another control in the main
    // window; focus leaving the window (overlay, message box, another app)
    // keeps them.
    private void PlayerFrame_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        var inMainWindow = e.NewFocus is DependencyObject target &&
                           ReferenceEquals(Window.GetWindow(target), Window.GetWindow(this));
        if (inMainWindow) _playerHasKeys = false;
    }

    // Whether the player takes M and S: always in a Debug build, and in a
    // Release build only when started with --player-keys (Andy, 2026-12-15).
#if DEBUG
    private static readonly bool PlayerKeys = true;
#else
    private static readonly bool PlayerKeys =
        Environment.GetCommandLineArgs().Contains("--player-keys", StringComparer.OrdinalIgnoreCase);
#endif

    // Arrows and Enter drive the disc's menus. Enter is the only way to
    // start a title, so it is what marks a pick. M asks the disc for its
    // top menu and S skips to 1 s before the end of the playlist playing
    // (Blu-ray), for start-up runs the disc won't leave by itself. Neither
    // is mentioned to users (Andy, 2026-12-08), and a released app takes
    // them only with the switch (PlayerKeys). A held Enter chooses once, so
    // the Enter that loaded the disc from the list can't run on into its
    // menu.
    private void Player_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_player == null || _playerDisc == null) return;

        if (PlayerKeys && e.Key is Key.M or Key.S)
        {
            if (e.Key == Key.M) _player.TopMenu();
            else                _player.SkipPlaylist();
            e.Handled = true;
            return;
        }

        LibVLCSharp.Shared.NavigationMode? mode = e.Key switch
        {
            Key.Up    => LibVLCSharp.Shared.NavigationMode.Up,
            Key.Down  => LibVLCSharp.Shared.NavigationMode.Down,
            Key.Left  => LibVLCSharp.Shared.NavigationMode.Left,
            Key.Right => LibVLCSharp.Shared.NavigationMode.Right,
            Key.Enter when !e.IsRepeat => LibVLCSharp.Shared.NavigationMode.Activate,
            _         => null,
        };
        if (mode is null) return;

        _player.Navigate(mode.Value);
        e.Handled = true;
    }

    // A pick, once the disc is back on its menu, and what the record has for
    // it. DVD: each title played, by number. Blu-ray: the playlists the
    // player matched to where the pick started (PickStart), each with the
    // title MakeMKV built from it or "not listed by MakeMKV"; more than one
    // is an ambiguous start. One match is used too: a pick that started
    // partway into a longer playlist (SPYxFAMILY's episode 2, played inside
    // the Play All) is its clip's own playlist, not the one that played
    // (G-T6, 2026-11-28). The playlist that played is shown only when no
    // start was recorded. The row selected is
    // the title of the playlist the disc actually played, when that playlist
    // is one of the candidates and has a title, even on an ambiguous start (Andy, 2026-11-26: 1776's "Piddle, Twiddle
    // & Resolve" must select title 14, not nothing, now that its scene-alone
    // playlist resolves to a title too); otherwise the only matching row
    // (DVD: the kept title's row for a copy MakeMKV skipped). With no single
    // match no row is selected, so Tab can't lead to the title picked before
    // (Andy, 2026-12-27). The Play All
    // rule, on a TV disc only (Andy, 2026-11-27; G-T12): on an ambiguous
    // start, when the playlist that played holds two or more other titles in
    // full (TitleRecord.Contains), it is a Play All, and the pick goes to the
    // other candidate - SPYxFAMILY's episode 1 starts its Play All. Movie
    // discs keep the playlist that played. The keys stay
    // with the player, except on a TV disc, where an unnamed played title's
    // Name cell opens for its episode.
    private void ShowPlayed(PickResult result)
    {
        if (_playerDisc is not { } disc) return;

        List<string> lines;
        List<TitleRecord> matches;
        if (result.DiscType == DiscType.BluRay)
        {
            var playlists = result.Start is { } start
                ? start.Candidates.Select(c => c.Playlist).ToList()
                : result.Playlist is { } playlist ? new List<string> { playlist } : new List<string>();
            var found = playlists.Select(p => (Playlist: p, Title: TitleForPlaylist(disc, p))).ToList();
            lines = found.Select(f => $"Playlist {f.Playlist}  \u2192  " +
                                      (f.Title is { } t ? $"title {t.Number}  {t.Duration}" : "not listed by MakeMKV"))
                         .ToList();
            if (playlists.Count > 1) lines.Insert(0, "Ambiguous start:");
            if (result.Start is { Candidates.Count: 0 } unmatched)
                lines.Add($"Playlist {result.Playlist} started on clip {unmatched.Clip}, which no playlist plays alone: no title matches it.");
            // The played playlist counts only when it is itself a candidate:
            // a pick that started partway in is matched to its clip instead.
            var candidates  = found.Where(f => f.Title != null).Select(f => f.Title!).ToList();
            var playedTitle = result.Playlist is { } played && playlists.Contains(played)
                ? TitleForPlaylist(disc, played)
                : null;
            // The disc's kind as shown above the list, which may not be saved
            // yet; the record's for a disc whose titles aren't listed.
            var kind = ReferenceEquals(_selectedDisc, disc) ? _identity?.Kind : disc.Kind;
            if (playedTitle != null && playlists.Count > 1 && kind == MediaKind.Tv &&
                playedTitle.Contains.Count >= 2)
            {
                matches = candidates.Where(t => !ReferenceEquals(t, playedTitle)).ToList();
                lines.Add($"Title {playedTitle.Number} holds titles {string.Join("+", playedTitle.Contains)} in full (a Play All), " +
                          (matches.Count == 1 ? $"so the pick goes to title {matches[0].Number}." : "so it is not taken as the pick."));
            }
            else
            {
                matches = playedTitle != null ? new List<TitleRecord> { playedTitle } : candidates;
            }
        }
        else
        {
            lines = result.Played
                .Select(p => DescribePlayed(disc, p))
                .ToList();
            matches = result.Played.Count == 1 && RowTitle(disc, result.Played[0]) is { } only
                ? new List<TitleRecord> { only }
                : new List<TitleRecord>();
        }

        if (ReferenceEquals(_selectedDisc, disc))
        {
            var row = matches.Count == 1 ? TitleRows.FirstOrDefault(r => r.Title == matches[0]) : null;
            TitleList.SelectedItem = row;
            if (row != null) TitleList.ScrollIntoView(row);
        }

        var text = string.Join(Environment.NewLine, lines);
        WritePlayerLog($"Played:{Environment.NewLine}{text}");
        ShowMessage(text, "Played", DialogIcon.Information);

        // On a TV disc a played title not yet named opens its Name cell with
        // the episode list, its Type set to Episode if it has none, so the
        // episode is picked straight away (Andy, 2026-11-27). Nothing in the
        // list is chosen for it: disc order and the source's order differ on some
        // shows. The edit takes focus, so the player gives up the keys until
        // it is clicked again.
        if (matches.Count == 1 && ReferenceEquals(_selectedDisc, disc) && !TitleList.IsReadOnly &&
            _identity is { Kind: MediaKind.Tv, Multiple: false } &&
            TitleRows.FirstOrDefault(r => r.Title == matches[0]) is { Name.Length: 0 } toName &&
            toName.Type is null or { IsEpisode: true })
        {
            toName.Type ??= TitleType.Episode;
            EditName(toName);
        }
    }

    // The playlists ("00800", as the player names them) of the listed
    // titles that passed the info run's check: what BluRayPicks may take as
    // a pick when the playlist blocks time search. A title's own playlist is
    // MakeMKV's, or for a clip title the playlist of that clip alone
    // (DiscPlaylist), as in TitleForPlaylist.
    private static IReadOnlySet<string> CheckedPlaylists(DiscRecord disc) =>
        disc.Titles
            .Where(t => t.Verified && TitleNaming.IsListed(t, disc))
            .Select(t => MakeMkvInfo.PlaylistFile(t.Playlist) ?? t.DiscPlaylist)
            .OfType<string>()
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // The title MakeMKV built from a Blu-ray playlist ("00800", as the
    // player names it), or null.
    // MakeMKV's own playlist first, then a title it built from the clip
    // that playlist alone plays (DiscPlaylist).
    private static TitleRecord? TitleForPlaylist(DiscRecord disc, string playlist) =>
        disc.Titles.FirstOrDefault(t => string.Equals(t.Playlist, playlist + ".mpls", StringComparison.OrdinalIgnoreCase)) ??
        disc.Titles.FirstOrDefault(t => string.Equals(t.DiscPlaylist, playlist + ".mpls", StringComparison.OrdinalIgnoreCase));

    // The title whose row a played DVD title lands on: its own, or the kept
    // title's for a copy MakeMKV skipped; for a title listed in parts
    // (DvdParts), the part holding the chapter the disc started it on. Null
    // when it has no row, or the part isn't known.
    private static TitleRecord? RowTitle(DiscRecord disc, PlayedTitle played)
    {
        var number = disc.Titles.FirstOrDefault(t => t.Number == played.Number)?.SameAs ?? played.Number;
        return disc.Titles.FirstOrDefault(t =>
            t.Number == number && t.RipName != null &&
            (t.Part == 0 || (played.Chapter is int chapter && t.PartChapters.Contains(chapter))));
    }

    // A played DVD title's line in the Played box. One listed in parts reads
    // as the part played, with that part's length; when the part isn't known,
    // the line says so and gives them all, for the user to choose.
    private static string DescribePlayed(DiscRecord disc, PlayedTitle played)
    {
        const string arrow = "\u2192";
        if (RowTitle(disc, played) is { Part: > 0 } part)
            return $"Title {part.Label}  {TimeSpan.FromSeconds(part.Seconds):hh\\:mm\\:ss}  {arrow}  " +
                   (part.Name.Length > 0 ? $"\"{part.Name}\"" : part.IsLeftOut ? "not named yet" : part.RipName);

        var line  = $"Title {played.Number}  {played.Length:hh\\:mm\\:ss}  {arrow}  ";
        var parts = disc.Titles.Where(t => t.Number == played.Number && t.Part > 0).OrderBy(t => t.Part).ToList();
        return parts.Count == 0
            ? line + Describe(disc, played.Number)
            : line + (played.Chapter is int chapter
                        ? $"started on chapter {chapter}, which is in none of its parts: "
                        : "the disc didn't say which of its parts started: ") +
              string.Join(", ", parts.Select(p => $"{p.Label} ({p.Duration})"));
    }

    // A DVD title number as the record has it: its name or MakeMKV's name,
    // or why there is none.
    private static string Describe(DiscRecord disc, int number)
    {
        var title = disc.Titles.FirstOrDefault(t => t.Number == number);
        if (title == null)
            return "not in the disc's title table";
        var prefix = "";
        if (title.SameAs is int kept)
        {
            prefix = $"same as title {kept}: ";
            title  = disc.Titles.FirstOrDefault(t => t.Number == kept);
            if (title == null) return prefix + "not in the disc's title table";
        }
        if (title.RipName == null)
            return prefix + "MakeMKV didn't list it";
        return prefix + (title.Name.Length > 0 ? $"\"{title.Name}\"" : title.RipName);
    }

    // Pick tracking stopped: the disc's row turns red with the error, as
    // any other failure in the jobs list does.
    private void PlayerFailed(Exception ex)
    {
        WritePlayerLog($"failed: {ex}");
        if (_playerJob is not { } job) return;
        job.IsStarting = false;
        job.Fail($"Player: {ex.Message}");
    }
}

// Colours for Rip mode's row states. The theme is frozen, so these
// are local rather than theme keys. Both are translucent: laid over
// the row they tint whatever surface is under it, so the theme's own
// text stays legible in the light and dark themes alike.
public static class RipColors
{
    public static readonly Color BackupFill = Color.FromArgb(0x59, 0x43, 0xA0, 0x47);
    public static readonly Color Failed     = Color.FromArgb(0x59, 0xD6, 0x45, 0x45);

    public static readonly SolidColorBrush FailedRow  = Frozen(new SolidColorBrush(Failed));

    // The title list's # cell: solid, with a white number, so a selected
    // row's blue doesn't mix into it (Andy, 2026-11-26).
    public static readonly SolidColorBrush RippedCell = Frozen(new SolidColorBrush(Color.FromRgb(0x2E, 0x7D, 0x32)));
    public static readonly SolidColorBrush FailedCell = Frozen(new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28)));
    // Failed the info run's check: amber, with a dark number. Deeper than
    // the Run window's yellow (0xFFC107), which means a short file there.
    public static readonly SolidColorBrush CheckFailedCell = Frozen(new SolidColorBrush(Color.FromRgb(0xFF, 0xA0, 0x00)));

    private static T Frozen<T>(T brush) where T : Freezable
    {
        brush.Freeze();
        return brush;
    }
}

public enum DriveState { Idle, BackingUp, Done, Failed }

// One row in the drives box. The row owns its disc's backup: the
// state, the progress fill and the cancel all live here, and the row
// survives drive refreshes so a backup is never reset by one.
public sealed class OpticalDriveRow : INotifyPropertyChanged
{
    public string Letter { get; }

    // A mounted ISO. Ejecting it would only empty the drive Windows made for
    // it, so that is left to Explorer, which takes the drive away too (Andy,
    // 2026-12-30).
    public bool IsImage { get; private set; }

    public OpticalDriveRow(string letter, string label, bool hasDisc, bool isImage)
    {
        Letter   = letter;
        _label   = label;
        _hasDisc = hasDisc;
        IsImage  = isImage;
    }

    private string _label;
    public string Label
    {
        get => _label;
        private set { if (_label == value) return; _label = value; OnPropertyChanged(); }
    }

    private bool _hasDisc;
    public bool HasDisc
    {
        get => _hasDisc;
        private set { if (_hasDisc == value) return; _hasDisc = value; OnPropertyChanged(); }
    }

    public DriveState State { get; private set; } = DriveState.Idle;

    // The disc the last backup was of, the Backup folder it went to,
    // whether it was logged (Write Log Files was on), and its output.
    public string    BackupDisc   { get; private set; } = "";
    public string    BackupFolder { get; private set; } = "";
    public bool      BackupLogged { get; private set; }
    public JobOutput Output       { get; private set; } = new("", "");

    private CancellationTokenSource? _backupCancel;
    public CancellationToken BackupToken => _backupCancel?.Token ?? CancellationToken.None;

    private double _progress;
    public double Progress
    {
        get => _progress;
        set
        {
            if (Math.Abs(_progress - value) < 0.001) return;
            _progress = value;
            Changed();
        }
    }

    // From a drive refresh. A finished or failed backup belongs to the
    // disc it was of: once that disc is out, the row is ready for the
    // next. A running backup is never touched.
    public void Update(string label, bool hasDisc, bool isImage)
    {
        bool discChanged = hasDisc != HasDisc || label != Label;
        Label   = label;
        HasDisc = hasDisc;
        IsImage = isImage;

        if (discChanged && State is DriveState.Done or DriveState.Failed)
            State = DriveState.Idle;

        Changed();
    }

    public void BeginBackup(string discName, string backupFolder, bool logged)
    {
        BackupDisc    = discName;
        BackupFolder  = backupFolder;
        BackupLogged  = logged;
        Output        = new JobOutput(discName, backupFolder);
        _progress     = 0;
        _backupCancel = new CancellationTokenSource();
        State         = DriveState.BackingUp;
        Changed();
    }

    public void CancelBackup() => _backupCancel?.Cancel();

    public void FinishBackup(DriveState state)
    {
        _backupCancel?.Dispose();
        _backupCancel = null;
        State = state;
        Changed();
    }

    // ── What the view binds to ───────────────────────────────────────

    public string ButtonText => State switch
    {
        DriveState.BackingUp => "Cancel",
        DriveState.Done      => "Eject",
        DriveState.Failed    => "Log",
        _                    => "Backup",
    };

    // Disabled only for a drive with no disc, or where it would eject a
    // mounted ISO. A missing Backup folder
    // does not disable it: a disabled button raises no click, so all it
    // could offer is a tooltip, which is too quiet for that mistake.
    public bool CanPress => State == DriveState.Done ? CanEject : State != DriveState.Idle || HasDisc;

    public bool CanEject => State != DriveState.BackingUp && !IsImage;

    public string ButtonHint => State switch
    {
        DriveState.BackingUp => $"Backing up {BackupDisc}: {Progress:P0}. Click to cancel.",
        DriveState.Done      => IsImage ? "A mounted ISO. Eject it in Explorer." : $"Eject {BackupDisc}.",
        DriveState.Failed    => BackupLogged
                                    ? $"The backup of {BackupDisc} failed. Open its log folder."
                                    : $"The backup of {BackupDisc} failed. Show its output.",
        _                    => HasDisc ? $"Back up {Label}." : "No disc in this drive.",
    };

    // Green up to the backup's progress while it runs, red after a
    // failure, nothing otherwise.
    public Brush? RowBrush => State switch
    {
        DriveState.BackingUp => ProgressBrush(Progress),
        DriveState.Failed    => RipColors.FailedRow,
        _                    => null,
    };

    public bool HasRowBrush => RowBrush != null;

    // The backup's progress as text, in its own column, so it shows while
    // the green fill is behind the row's button. Empty when not backing up.
    public string Percent => State == DriveState.BackingUp ? $"{Progress:P0}" : "";

    // A hard edge at the progress point: the fill colour to the left,
    // clear to the right.
    private static Brush ProgressBrush(double fraction)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
        brush.GradientStops.Add(new GradientStop(RipColors.BackupFill, 0));
        brush.GradientStops.Add(new GradientStop(RipColors.BackupFill, fraction));
        brush.GradientStops.Add(new GradientStop(Colors.Transparent, fraction));
        brush.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
        brush.Freeze();
        return brush;
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(ButtonText));
        OnPropertyChanged(nameof(CanPress));
        OnPropertyChanged(nameof(CanEject));
        OnPropertyChanged(nameof(ButtonHint));
        OnPropertyChanged(nameof(RowBrush));
        OnPropertyChanged(nameof(HasRowBrush));
        OnPropertyChanged(nameof(Percent));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

// Ejects an optical drive's tray, and tells a mounted ISO from a real
// drive. .NET has no call for either, so both go to the drive directly:
// open the volume, then send it IOCTL_STORAGE_EJECT_MEDIA or
// IOCTL_STORAGE_QUERY_PROPERTY.
internal static class OpticalDrive
{
    private const uint GenericRead           = 0x80000000;
    private const uint FileShareReadWrite    = 0x00000003;
    private const uint OpenExisting          = 3;
    private const uint IoctlStorageEjectMedia = 0x002D4808;
    private const uint IoctlStorageQueryProperty = 0x002D1400;

    // STORAGE_BUS_TYPE: how Windows says the drive is attached.
    private const int BusTypeVirtual           = 14;
    private const int BusTypeFileBackedVirtual = 15;

    // STORAGE_PROPERTY_QUERY; all zero asks for the device's descriptor.
    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyQuery { public int PropertyId, QueryType, Additional; }

    // STORAGE_DEVICE_DESCRIPTOR, down to the bus type.
    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceDescriptor
    {
        public int  Version, Size;
        public byte DeviceType, DeviceTypeModifier, RemovableMedia, CommandQueueing;
        public int  VendorIdOffset, ProductIdOffset, ProductRevisionOffset, SerialNumberOffset;
        public int  BusType;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFile(
        string fileName, uint access, uint share, IntPtr security,
        uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle device, uint code, IntPtr inBuffer, uint inSize,
        IntPtr outBuffer, uint outSize, out uint returned, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle device, uint code, in PropertyQuery inBuffer, int inSize,
        out DeviceDescriptor outBuffer, int outSize, out int returned, IntPtr overlapped);

    // Whether the drive is a mounted ISO. A drive that doesn't answer is
    // taken for a real one.
    public static bool IsImage(string driveLetter)
    {
        using var handle = CreateFile(
            $@"\\.\{driveLetter.TrimEnd('\\')}", 0, FileShareReadWrite,
            IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        return !handle.IsInvalid &&
               DeviceIoControl(handle, IoctlStorageQueryProperty, new PropertyQuery(), Marshal.SizeOf<PropertyQuery>(),
                   out var device, Marshal.SizeOf<DeviceDescriptor>(), out _, IntPtr.Zero) &&
               device.BusType is BusTypeVirtual or BusTypeFileBackedVirtual;
    }

    // Throws Win32Exception with Windows' own message on failure.
    public static void Eject(string driveLetter)
    {
        using var handle = CreateFile(
            $@"\\.\{driveLetter.TrimEnd('\\')}", GenericRead, FileShareReadWrite,
            IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (handle.IsInvalid)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        if (!DeviceIoControl(handle, IoctlStorageEjectMedia, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, IntPtr.Zero))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }
}

// Sizes the windows VLC puts inside the player's panel window to fill it.
// VLC lays out its video inside its own window whenever that window is
// resized, so sizing it is enough.
//
// Also tells when VLC opens a top-level window for a picture (WatchStray),
// hides and shows it (Hide, Show), and tells whether VLC still has a window
// in the panel (HasVlcWindow), for DiscPlayer's restart into the player
// (group AO). Never moves or sizes VLC's own window: moving it into the
// panel was tried and fails, since VLC keeps sizing it as a framed window
// and it grows without end (2026-12-22, 12:36).
internal static class VideoWindow
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    private delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
    private delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

    private const uint SwpNoZOrder   = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const int  GwlStyle      = -16;
    private const long WsChild       = 0x40000000;
    private const uint EventObjectShow      = 0x8002;
    private const uint WinEventOutOfContext = 0;
    private const int  ObjIdWindow          = 0;
    private const int  SwHide               = 0;
    private const int  SwShowNoActivate     = 4;

    // VLC's video windows: "VLC video main <number>" holds "VLC video output <number>", the same
    // class embedded or top-level (measured 2026-12-22).
    private const string VlcClass     = "VLC";
    private const string VlcMainClass = "VLC video main ";

    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] private static extern IntPtr GetParent(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, EnumProc proc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int size);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc proc, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(IntPtr hwnd, int command);

    // `panel` is the window handle VLC was given. Only its direct children
    // are sized; VLC places the windows inside those itself.
    public static void FillParent(IntPtr panel)
    {
        if (panel == IntPtr.Zero || !GetClientRect(panel, out var client)) return;

        var children = new List<IntPtr>();
        EnumChildWindows(panel, (hwnd, _) =>
        {
            if (GetParent(hwnd) == panel) children.Add(hwnd);
            return true;
        }, IntPtr.Zero);

        foreach (var child in children)
            SetWindowPos(child, IntPtr.Zero, 0, 0, client.Right, client.Bottom, SwpNoZOrder | SwpNoActivate);
    }

    // Whether VLC has a window anywhere inside `panel`.
    public static bool HasVlcWindow(IntPtr panel)
    {
        if (panel == IntPtr.Zero) return false;
        var found = false;
        EnumChildWindows(panel, (hwnd, _) =>
        {
            found = ClassOf(hwnd).StartsWith(VlcClass, StringComparison.Ordinal);
            return !found;
        }, IntPtr.Zero);
        return found;
    }

    // For as long as the returned object lives, `found` is called with each top-level video window
    // VLC shows in this process. Create and dispose it on the UI thread: Windows hands the events to
    // the thread that asked for them, so `found` runs there too.
    public static IDisposable WatchStray(Action<IntPtr> found) => new StrayWatch(found);

    // Hide and show a window VLC made. Async: the request goes to the window's own thread (VLC's)
    // and the caller doesn't wait on it, as Stop doesn't run on the UI thread (DiscPlayer.CloseAsync).
    public static void Hide(IntPtr window) => ShowWindowAsync(window, SwHide);
    public static void Show(IntPtr window) => ShowWindowAsync(window, SwShowNoActivate);

    private static string ClassOf(IntPtr hwnd)
    {
        var name = new StringBuilder(256);
        return GetClassName(hwnd, name, name.Capacity) > 0 ? name.ToString() : "";
    }

    private sealed class StrayWatch : IDisposable
    {
        private readonly Action<IntPtr> _found;
        private readonly WinEventProc _proc;   // held here so it lives as long as the hook that calls it
        private readonly IntPtr _hook;

        public StrayWatch(Action<IntPtr> found)
        {
            _found = found;
            _proc  = OnShow;
            _hook  = SetWinEventHook(EventObjectShow, EventObjectShow, IntPtr.Zero, _proc,
                                     (uint)Environment.ProcessId, 0, WinEventOutOfContext);
        }

        private void OnShow(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            if (hwnd == IntPtr.Zero || idObject != ObjIdWindow) return;
            if (((long)GetWindowLongPtr(hwnd, GwlStyle) & WsChild) != 0) return;
            if (ClassOf(hwnd).StartsWith(VlcMainClass, StringComparison.Ordinal)) _found(hwnd);
        }

        public void Dispose()
        {
            if (_hook != IntPtr.Zero) UnhookWinEvent(_hook);
        }
    }
}
