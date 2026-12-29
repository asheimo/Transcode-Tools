// ============================================================
// MainWindow.xaml.cs
// ============================================================

using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace TranscodeTools;

public partial class MainWindow : Window
{
    // ── Track collections ────────────────────────────────────────────
    public ObservableCollection<RemuxVideoTrack>    RemuxVideoTracks    { get; } = new();
    public ObservableCollection<RemuxAudioTrack>    RemuxAudioTracks    { get; } = new();
    public ObservableCollection<RemuxSubtitleTrack> RemuxSubtitleTracks { get; } = new();
    public ObservableCollection<TranscodeVideoTrack>    TranscodeVideoTracks    { get; } = new();
    public ObservableCollection<TranscodeAudioTrack>    TranscodeAudioTracks    { get; } = new();
    public ObservableCollection<TranscodeSubtitleTrack> TranscodeSubtitleTracks { get; } = new();

    // ── Transcode dropdown option lists ─────────────────────────────
    // Static lists used as ItemsSource for the ComboBoxes in the Transcode
    // video and audio tables. Defined here so the XAML can bind to them via
    // RelativeSource. In VB.NET WinForms these were hard-coded into the
    // DataGridViewComboBoxColumn.Items collection in the Designer.
    public static readonly IReadOnlyList<string> VideoResolutionOptions =
        ["Keep", "480p", "720p", "1080p", "2160p"];
    public static readonly IReadOnlyList<string> VideoOutputFormatOptions =
        ["hevc (default)", "h.264"];
    public static readonly IReadOnlyList<string> VideoFrameRateOptions =
        ["Keep", "30000/1001", "24000/1001"];
    public static readonly IReadOnlyList<string> AudioFormatOptions =
        ["Keep", "eac3", "ac3"];
    public static readonly IReadOnlyList<string> AudioWidthOptions =
        ["Keep", "Surround", "Stereo", "Mono"];
    public static readonly IReadOnlyList<string> AudioBitRateOptions =
        ["Keep", "1536", "768", "640", "320", "192"];

    // ── File browser state ───────────────────────────────────────────
    // The currently selected input folder path, e.g. "H:\Video"
    private string _inputDirectory = "";

    // The currently selected movie subfolder name, e.g. "Casino Royale (2006)"
    private string _selectedMovieFolder = "";

    // Drag-and-drop state for the audio and subtitle ListViews
    // Stores the index of the row being dragged
    private int _dragFromIndex = -1;

    // Which list is being dragged (so MouseMove knows which list to act on)
    private ListView? _dragSourceList;

    // ── User mode ────────────────────────────────────────────────────
    // One enum value is the single source of truth for which mode is showing.
    // _isTranscodeMode used to be a bool field of its own; it is now a
    // read-only view over _mode, so the existing call sites that ask
    // "is this Transcode?" keep working unchanged. It keeps its field-style
    // name for that reason. "!_isTranscodeMode" in those call sites means
    // Remux: their code only runs from the Remux/Transcode layout, which is
    // hidden in Rip mode.
    private UserMode _mode = UserMode.Remux;
    private bool _isTranscodeMode => _mode == UserMode.Transcode;

    // Remux and Transcode always open at the size set in MainWindow.xaml,
    // read back in the constructor so the XAML stays the one place it is
    // set. Rip has its own, remembered size (AppSettings.RipWindow*).
    private Size _fileModeSize;

    // Known extras category suffixes — split on the LAST dash in the filename,
    // then check if what follows is one of these known types.
    // This fixes the original bug where filenames containing dashes
    // (e.g. "Ian Fleming - Secret Road To Paradise-featurette") were
    // misidentified because the code split on the first dash instead of the last.
    // The suffixes are Plex's extras types, kept in one place
    // (TitleType.Extras) for Remux and Rip mode's naming alike.
    private static readonly HashSet<string> KnownCategories =
        TitleType.Extras.Select(t => t.Suffix).ToHashSet(StringComparer.OrdinalIgnoreCase);

    // ── Constructor ──────────────────────────────────────────────────
    public MainWindow()
    {
        InitializeComponent();

        RemuxVideoList.ItemsSource        = RemuxVideoTracks;
        RemuxAudioList.ItemsSource        = RemuxAudioTracks;
        RemuxSubtitleList.ItemsSource     = RemuxSubtitleTracks;
        TranscodeVideoList.ItemsSource    = TranscodeVideoTracks;
        TranscodeAudioList.ItemsSource    = TranscodeAudioTracks;
        TranscodeSubtitleList.ItemsSource = TranscodeSubtitleTracks;

        _fileModeSize = new Size(Width, Height);
        SelectStartupMode();
    }

    // Checks the leftmost mode button that is showing. Done here rather than
    // with IsChecked in the XAML: a Checked event raised from XAML fires while
    // the window is still being built, before the controls ModeChanged touches
    // exist. Once the Rip/Remux/Transcode preferences exist, an unchosen mode's
    // button is collapsed and this picks the leftmost one left.
    private void SelectStartupMode()
    {
        var first = ModeBar.Children
            .OfType<RadioButton>()
            .FirstOrDefault(rb => rb.Visibility == Visibility.Visible);
        if (first != null)
            first.IsChecked = true;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        RefreshHistoryDropdowns();

        UpdateSubtitleEditButton();

        if (AppSettings.Recovery is { } recovery)
            ShowSettingsRecovery(recovery);
    }

    // Says what could not be read from settings.json, then opens
    // Preferences so the settings that went back to defaults can be
    // confirmed or fixed.
    private void ShowSettingsRecovery(SettingsRecovery recovery)
    {
        var text = recovery.Defaulted is { } defaulted
            ? "settings.json could not be read in full. " +
              (defaulted.Count == 0
                  ? "Every setting was recovered."
                  : $"These settings went back to their defaults:\n\n{string.Join("\n", defaulted)}") +
              (recovery.KeptAs is { } keptAs
                  ? $"\n\nThe damaged file was kept as {keptAs}."
                  : $"\n\nThe damaged file could not be kept aside: {recovery.Problem}")
            : $"settings.json could not be read: {recovery.Problem}\n\nEvery setting is at its default.";

        MessageBox.Show(this, text + "\n\nPreferences will open so you can check them.",
            "Settings Recovered", MessageBoxButton.OK, MessageBoxImage.Warning);
        OpenPreferences();
    }

    // ── Mode switch ──────────────────────────────────────────────────
    // All three mode buttons share this handler. WPF only raises Checked on
    // the button that became checked, so "sender" is the new mode.
    private void ModeChanged(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { IsChecked: true } radio) return;

        var previous = _mode;
        _mode = radio == RipRadio       ? UserMode.Rip
              : radio == TranscodeRadio ? UserMode.Transcode
              :                           UserMode.Remux;

        // Each mode runs on its own (Andy, 2026-12-22): a player open in the
        // mode being left closes. The Play window is Remux's; the Rip player
        // stops when its view is hidden (RipView). With both never open at
        // once, VLC's own window can't be caught into the wrong one
        // (VideoWindow.CatchStray). Backups, rips and runs carry on.
        if (previous != _mode) App.Forget(PlayWindow.CloseOpenAsync());

        ApplyModeLayout();
        ApplyModeWindowSize(previous);

        RemuxPanel.Visibility     = _isTranscodeMode ? Visibility.Collapsed : Visibility.Visible;
        TranscodePanel.Visibility = _isTranscodeMode ? Visibility.Visible   : Visibility.Collapsed;

        var btnRemux = new[] { PlayBtn, OpenInSubtitleEditBtn, OpenFolderBtn };
        if (SaveTranscodeBtn == null) return;

        SaveRemuxBtn.Visibility            = _isTranscodeMode ? Visibility.Collapsed : Visibility.Visible;
        SaveTranscodeBtn.Visibility        = _isTranscodeMode ? Visibility.Visible   : Visibility.Collapsed;
        ViewRemuxCommandBtn.Visibility     = _isTranscodeMode ? Visibility.Collapsed : Visibility.Visible;
        ViewTranscodeCommandBtn.Visibility = _isTranscodeMode ? Visibility.Visible   : Visibility.Collapsed;
        RunMenuItem.Header                 = _isTranscodeMode ? "Run Transcode"       : "Run Remux";

        // Remux View Command is only valid when a settings file exists.
        // Reset to disabled on mode switch — it will be re-enabled when a
        // leaf with a green background is selected.
        ViewRemuxCommandBtn.IsEnabled = false;

        foreach (var btn in btnRemux)
            if (btn != null)
                btn.Visibility = _isTranscodeMode ? Visibility.Collapsed : Visibility.Visible;

        // Full reset on mode switch — same behaviour as the original app.
        // The input/output directories will differ between Remux and Transcode
        // so everything needs to be cleared for a fresh start.
        _inputDirectory      = "";
        _selectedMovieFolder = "";
        InputDirectoryBox.Text  = "";
        OutputDirectoryBox.Text = "";
        // Rip mode adds to the Input history list (its Output shares it), so
        // the lists are reloaded on every switch.
        RefreshHistoryDropdowns();
        FolderList.Items.Clear();
        FileTree.Items.Clear();
        ClearTrackTables();
        HideSelectedFileBar();
    }

    // Swaps between the Rip view and the shared Remux/Transcode layout.
    // Rip has no Run window, so Run and its separator are hidden there.
    private void ApplyModeLayout()
    {
        bool rip = _mode == UserMode.Rip;
        var ripOnly  = rip ? Visibility.Visible   : Visibility.Collapsed;
        var fileOnly = rip ? Visibility.Collapsed : Visibility.Visible;

        RipContent.Visibility      = ripOnly;
        FileModeContent.Visibility = fileOnly;
        BottomButtonBar.Visibility = fileOnly;

        RunMenuItem.Visibility  = fileOnly;
        RunSeparator.Visibility = fileOnly;
        WindowMenu.Visibility   = ripOnly;

        // Rip's Input is where new backups are written, so it is named Backup.
        OpenInputMenuItem.Header         = rip ? "Open Backup Directory" : "Open Input Directory";
        ClearInputHistoryMenuItem.Header = rip ? "Clear Backup History"  : "Clear Input History";
    }

    // Rip mode has its own window size, remembered between runs; Remux and
    // Transcode share the fixed size from the XAML. Only a switch into or
    // out of Rip changes the size.
    private void ApplyModeWindowSize(UserMode previous)
    {
        bool wasRip = previous == UserMode.Rip;
        bool isRip  = _mode    == UserMode.Rip;
        if (wasRip == isRip) return;

        if (wasRip)
        {
            SaveRipWindowSize();
            SetWindowSize(_fileModeSize);
        }
        else
        {
            SetWindowSize(new Size(AppSettings.Instance.RipWindowWidth, AppSettings.Instance.RipWindowHeight));
        }
    }

    // A maximized or minimized window's own Width/Height is not the size it
    // returns to, so RestoreBounds is saved instead.
    private void SaveRipWindowSize()
    {
        var size = WindowState == WindowState.Normal ? new Size(Width, Height) : RestoreBounds.Size;
        AppSettings.Instance.RipWindowWidth  = size.Width;
        AppSettings.Instance.RipWindowHeight = size.Height;
        AppSettings.Instance.Save();
    }

    // Shrinks the size to fit the usable area of the screen the window is
    // on, and once the window is showing moves it up or left as needed so
    // the whole window stays on that screen. Before it shows, CenterScreen
    // places it.
    private void SetWindowSize(Size size)
    {
        var area = MonitorWorkArea.For(this);
        Width  = Math.Min(size.Width,  area.Width);
        Height = Math.Min(size.Height, area.Height);

        if (!IsLoaded) return;
        Left = Math.Max(area.Left, Math.Min(Left, area.Right  - Width));
        Top  = Math.Max(area.Top,  Math.Min(Top,  area.Bottom - Height));
    }

    // While the Rip view still holds VLC the close waits: the player is
    // released first (RipView.ReleasePlayerAsync stops it off the UI thread),
    // then the window closes again. A second click on X while that runs is
    // ignored. On an app-wide shutdown (App's error handler) the close can't
    // be held and the process ends without the release.
    private bool _releasingPlayer;

    protected override async void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Asked once: the player's release below closes the window again.
        if (!_releasingPlayer && !RipContent.MayDropChanges())
        {
            e.Cancel = true;
            return;
        }

        if (RipContent.HasPlayer || PlayWindow.IsOpen)
        {
            e.Cancel = true;
            if (_releasingPlayer) return;
            _releasingPlayer = true;
            await PlayWindow.CloseOpenAsync();
            await RipContent.ReleasePlayerAsync();
            Close();
            return;
        }

        if (_mode == UserMode.Rip)
            SaveRipWindowSize();
        base.OnClosing(e);
    }

    // ── Directory selection ──────────────────────────────────────────
    // The File menu's Open/Clear items are shared by every mode; in Rip mode
    // they act on Rip's own pickers.
    private void OpenInputDirectory_Click(object sender, RoutedEventArgs e)
    {
        if (_mode == UserMode.Rip)
        {
            RipContent.BrowseBackup();
            return;
        }

        var path = BrowseFolder("Select Input Directory");
        if (path == null) return;

        LoadInputDirectory(path);
    }

    private void OpenOutputDirectory_Click(object sender, RoutedEventArgs e)
    {
        if (_mode == UserMode.Rip)
        {
            RipContent.BrowseOutput();
            return;
        }

        var path = BrowseFolder("Select Output Directory");
        if (path == null) return;

        LoadOutputDirectory(path);
    }

    // ── History dropdown handlers ────────────────────────────────────
    // Fire when the user selects an item from the recent folders dropdown.
    // _suppressDirectorySelection guards against the handler firing when
    // we programmatically set the ItemsSource (which triggers SelectionChanged).
    private bool _suppressDirectorySelection = false;

    private void InputDirectoryBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressDirectorySelection) return;
        if (InputDirectoryBox.SelectedItem is not string selected) return;
        LoadInputDirectory(selected);
    }

    private void OutputDirectoryBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressDirectorySelection) return;
        if (OutputDirectoryBox.SelectedItem is not string selected) return;
        LoadOutputDirectory(selected);
    }

    // ── Directory load helpers ───────────────────────────────────────
    // Shared logic for both Browse and history selection so both paths
    // behave identically.

    private void LoadInputDirectory(string folder)
    {
        // Without the mode's tools the folder isn't loaded, and the box goes
        // back to the folder it showed. That waits until the box has finished
        // with the pick that brought us here.
        if (!ToolPaths.Ready(this, _mode))
        {
            Dispatcher.BeginInvoke(() => RefreshHistoryDropdowns(inputText: _inputDirectory));
            return;
        }

        _inputDirectory = folder;
        AppSettings.Instance.AddRecentInput(folder);
        AppSettings.Instance.Save();
        // Pass the current folder so RefreshHistoryDropdowns sets Text
        // inside the suppress block, preventing a second SelectionChanged.
        RefreshHistoryDropdowns(inputText: folder);
        LoadMovieFolders(folder);

        FileTree.Items.Clear();
        ClearTrackTables();
        HideSelectedFileBar();

        OfferToDeleteOldSettings(folder);
    }

    // Settings .txt files (a saved command line) are no longer read: a
    // file's settings are now a JSON record. Old ones found under the
    // Input folder's Remux\ and Transcode\ are offered for deletion, with
    // Delete as the default (Andy, 2026-11-29). Cancel leaves them, and
    // they are offered again the next time the folder is loaded.
    private void OfferToDeleteOldSettings(string inputDirectory)
    {
        List<string> oldFiles;
        try
        {
            oldFiles = FileSettings.OldTextFiles(inputDirectory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Could not look for old settings files:\n{ex.Message}",
                "Old Settings Files", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (oldFiles.Count == 0) return;

        var count = oldFiles.Count == 1 ? "1 old settings file (.txt) found. It is" : $"{oldFiles.Count} old settings files (.txt) found. They are";
        if (!ConfirmDialog.Show(this,
                $"{count} no longer used: settings are now saved as .json files, " +
                "so files that had settings need them saved again.\n\nDelete them?",
                "Old Settings Files", "Delete"))
            return;

        var failed = new List<string>();
        foreach (var path in oldFiles)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed.Add($"{path}: {ex.Message}");
            }
        }

        if (failed.Count > 0)
            MessageBox.Show(this, $"These could not be deleted:\n\n{string.Join("\n", failed.Take(20))}",
                "Old Settings Files", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void LoadOutputDirectory(string folder)
    {
        AppSettings.Instance.AddRecentOutput(folder);
        AppSettings.Instance.Save();
        RefreshHistoryDropdowns(outputText: folder);
    }

    // Repopulates both ComboBox ItemsSource lists from saved history.
    // Uses a suppress flag to prevent SelectionChanged firing during the update.
    // inputText/outputText: when provided, sets the ComboBox text inside the
    // suppress block so the assignment never fires SelectionChanged outside it.
    private void RefreshHistoryDropdowns(string? inputText = null, string? outputText = null)
    {
        _suppressDirectorySelection = true;

        var currentInput  = inputText  ?? InputDirectoryBox.Text;
        var currentOutput = outputText ?? OutputDirectoryBox.Text;

        InputDirectoryBox.ItemsSource  = AppSettings.Instance.RecentInputFolders.ToList();
        OutputDirectoryBox.ItemsSource = AppSettings.Instance.RecentOutputFolders.ToList();

        // Set text inside the suppress block. We do NOT clear SelectedItem here
        // as that also clears Text on an editable ComboBox. Instead, setting
        // Text directly is sufficient — the suppress flag prevents SelectionChanged
        // from firing while we are inside this method.
        InputDirectoryBox.Text  = currentInput;
        OutputDirectoryBox.Text = currentOutput;

        _suppressDirectorySelection = false;
    }

    private static string? BrowseFolder(string title)
    {
        var dialog = new OpenFolderDialog { Title = title };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    // ── Load movie folders into the left list ────────────────────────
    // Scans the input directory for subfolders, skipping the app's own
    // folders (ExcludedFolders), which hold settings and logs, not source
    // material.
    // Regex to detect a (YYYY) year pattern anywhere in a folder name.
    internal static readonly Regex YearPattern = new(@"\(\d{4}\)", RegexOptions.Compiled);

    // Regex to detect an existing resolution suffix e.g. -1080p, -2160p, -480p, -720p, -4K
    internal static readonly Regex ResolutionSuffix =
        new(@"-(4K|2160p|1080p|720p|480p|576p)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Regex to detect TV episode naming: S01E01, S01E01E02, etc. Episodes
    // take two or three digits (three when the season has 100 or more;
    // Andy, 2026-11-27) and seasons two to four (year-numbered seasons).
    // Used to skip episode files from title case correction.
    internal static readonly Regex EpisodePattern =
        new(@"\bS\d{2,4}E\d{2,3}(?:E\d{2,3})*\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private void LoadMovieFolders(string rootPath)
    {
        FolderList.Items.Clear();

        // Collect movie FolderNodes separately so we can run corrections
        // after the tree is built. TV show nodes are added directly.
        var movieNodes = new List<FolderNode>();

        try
        {
            var folders = Directory.GetDirectories(rootPath)
                .Select(Path.GetFileName)
                .Where(name => name != null && !ExcludedFolders.Contains(name))
                .OrderBy(name => name);

            foreach (var folderName in folders)
            {
                if (folderName == null) continue;

                var folderPath = Path.Combine(rootPath, folderName);

                // Detect whether this is a TV show (contains subfolders)
                // or a movie (contains .mkv files directly).
                // A folder with subfolders is treated as a TV show — its
                // subfolders are assumed to be seasons.
                var subFolders = Directory.GetDirectories(folderPath);

                if (subFolders.Length > 0)
                {
                    // ── TV show node ──────────────────────────────────
                    var showNode = new ShowNode { DisplayName = folderName };

                    foreach (var seasonPath in subFolders.OrderBy(s => s))
                    {
                        var seasonName = Path.GetFileName(seasonPath);
                        if (seasonName == null) continue;

                        showNode.Children.Add(new SeasonNode
                        {
                            DisplayName = seasonName,
                            // FolderPath is relative to input directory —
                            // "Show Name\Season 01" — used as _selectedMovieFolder
                            FolderPath  = Path.Combine(folderName, seasonName)
                        });
                    }

                    if (ShowFolder.HasOwnFiles(folderPath))
                        showNode.Children.Add(new SeasonNode
                        {
                            DisplayName = ShowFolder.OwnFilesLabel,
                            FolderPath  = folderName,
                        });

                    FolderList.Items.Add(showNode);
                }
                else
                {
                    // ── Movie folder node ─────────────────────────────
                    var node = new FolderNode
                    {
                        DisplayName    = folderName,
                        FolderPath     = folderName,
                        HasYearWarning = !YearPattern.IsMatch(folderName)
                    };
                    FolderList.Items.Add(node);
                    movieNodes.Add(node);
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not read directory:\n{ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // ── Load-time order: title case first, resolution append second ──
        // Title case runs first so the resolution suffix (e.g. -1080p) is
        // never passed through ToTitleCase and mangled to -1080P.
        // Both features are remux-only — transcode assumes folder names are correct.
        if (!_isTranscodeMode && AppSettings.Instance.TitleCaseEnabled)
        {
            if (movieNodes.Count > 0)
                ApplyTitleCaseCorrections(rootPath, movieNodes);

            // Silently fix subfolder names (extras, featurettes, etc.) under
            // any folder that has subfolders. No dialog — applied automatically.
            ApplySubfolderTitleCase(rootPath);
        }
    }

    // ── Title Case Correction ─────────────────────────────────────────
    // Proposes the title-cased name (TitleCase) of each movie folder whose
    // name differs from it.
    // A summary dialog lets the user review and selectively apply renames.
    private void ApplyTitleCaseCorrections(string rootPath, List<FolderNode> movieNodes)
    {
        var acronyms = AppSettings.Instance.TitleCaseAcronyms;

        // Build list of proposed renames
        var proposals = new List<(FolderNode Node, string OldName, string NewName)>();

        foreach (var node in movieNodes)
        {
            var folderName = node.FolderPath; // FolderPath == folder name for movies
            var corrected  = TitleCase.Apply(folderName, acronyms);

            if (!corrected.Equals(folderName, StringComparison.Ordinal))
                proposals.Add((node, folderName, corrected));
        }

        if (proposals.Count == 0) return;

        // Show summary dialog — user can uncheck items they don't want renamed
        ShowTitleCaseSummaryDialog(rootPath, proposals);
    }

    // Silently applies title case to all subfolders under any top-level folder
    // that has subfolders (movie extras, featurettes, etc.).
    // Also renames the .mkv file inside each subfolder if it matches the old
    // subfolder name, and updates any matching settings records.
    // No dialog — runs automatically on folder load.
    private void ApplySubfolderTitleCase(string rootPath)
    {
        var acronyms = AppSettings.Instance.TitleCaseAcronyms;

        var topFolders = Directory.GetDirectories(rootPath)
            .Where(p => !ExcludedFolders.Contains(Path.GetFileName(p)));

        foreach (var topPath in topFolders)
        {
            var topName    = Path.GetFileName(topPath);
            if (topName == null) continue;

            var subFolders = Directory.GetDirectories(topPath);
            if (subFolders.Length == 0) continue; // movie without extras — skip

            foreach (var subPath in subFolders)
            {
                var oldName = Path.GetFileName(subPath);
                if (oldName == null) continue;

                var newName = TitleCase.Apply(oldName, acronyms);
                if (newName.Equals(oldName, StringComparison.Ordinal)) continue;

                var oldPath = subPath;
                var newPath = Path.Combine(topPath, newName);

                // Skip if destination already exists and is not a case-only rename
                if (Directory.Exists(newPath) &&
                    !oldPath.Equals(newPath, StringComparison.OrdinalIgnoreCase)) continue;

                try
                {
                    // Two-step rename for case-only changes (Windows case-insensitive FS)
                    if (oldPath.Equals(newPath, StringComparison.OrdinalIgnoreCase))
                    {
                        var tempPath = newPath + "_tmp_rename_";
                        Directory.Move(oldPath, tempPath);
                        Directory.Move(tempPath, newPath);
                    }
                    else
                    {
                        Directory.Move(oldPath, newPath);
                    }
                }
                catch { continue; /* Best effort — skip subfolders we can't rename */ }

                // ── Rename matching .mkv inside the subfolder ─────────────
                // Plex expects the file to match the folder name.
                // Only rename if the file's base name matches the OLD folder name.
                var oldNameNoExt = Path.GetFileNameWithoutExtension(oldName);
                var newNameNoExt = Path.GetFileNameWithoutExtension(newName);
                var oldMkv       = Path.Combine(newPath, oldNameNoExt + ".mkv");
                var newMkv       = Path.Combine(newPath, newNameNoExt + ".mkv");

                if (File.Exists(oldMkv) &&
                    !oldMkv.Equals(newMkv, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        if (oldMkv.Equals(newMkv, StringComparison.OrdinalIgnoreCase))
                        {
                            var tempMkv = newMkv + "_tmp_rename_";
                            File.Move(oldMkv, tempMkv);
                            File.Move(tempMkv, newMkv);
                        }
                        else
                        {
                            File.Move(oldMkv, newMkv);
                        }

                        // Also rename matching settings records
                        RenameSettingsFiles(rootPath,
                            Path.Combine(topName, newName),
                            oldNameNoExt + ".mkv",
                            newNameNoExt + ".mkv");
                    }
                    catch { /* Best effort */ }
                }
            }
        }
    }

    // Silently applies title case to .mkv filenames within a folder on selection.
    // A movie folder's main title file takes the folder's spelling
    // (TitleCase.ApplyToMovieFile). Skips episode files (S##E## pattern).
    // Renames matching settings records via RenameSettingsFiles.
    private void ApplyFileTitleCase(string fullFolderPath, string folderPath, bool isTvSeason)
    {
        var acronyms = AppSettings.Instance.TitleCaseAcronyms;
        var rootPath = _inputDirectory;

        string[] files;
        try { files = Directory.GetFiles(fullFolderPath, "*.mkv"); }
        catch { return; }

        foreach (var filePath in files)
        {
            var fileName  = Path.GetFileName(filePath);
            var nameNoExt = Path.GetFileNameWithoutExtension(fileName);

            // Detect category suffix (last dash split)
            var lastDash = nameNoExt.LastIndexOf('-');
            var hasCategory = lastDash > 0 &&
                              KnownCategories.Contains(nameNoExt.Substring(lastDash + 1));

            // In a movie folder, no category = main title
            var isMainTitle = !isTvSeason && !hasCategory;

            // Skip TV episode files (S01E01 pattern)
            if (EpisodePattern.IsMatch(nameNoExt)) continue;

            var newNameNoExt = isMainTitle
                ? TitleCase.ApplyToMovieFile(nameNoExt, folderPath, acronyms)
                : TitleCase.Apply(nameNoExt, acronyms);
            if (newNameNoExt.Equals(nameNoExt, StringComparison.Ordinal)) continue;

            var newFileName = newNameNoExt + ".mkv";
            var newFilePath = Path.Combine(fullFolderPath, newFileName);

            // Skip if destination already exists and isn't a case-only rename
            if (File.Exists(newFilePath) &&
                !filePath.Equals(newFilePath, StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                if (filePath.Equals(newFilePath, StringComparison.OrdinalIgnoreCase))
                {
                    var tempPath = newFilePath + "_tmp_rename_";
                    File.Move(filePath, tempPath);
                    File.Move(tempPath, newFilePath);
                }
                else
                {
                    File.Move(filePath, newFilePath);
                }

                RenameSettingsFiles(rootPath, folderPath, fileName, newFileName);
            }
            catch { /* Best effort — skip files we can't rename */ }
        }
    }

    // Shows the title case summary dialog with per-item checkboxes.
    // Applies only the checked renames on OK.
    private void ShowTitleCaseSummaryDialog(
        string rootPath,
        List<(FolderNode Node, string OldName, string NewName)> proposals)
    {
        var win = new Window
        {
            Title                 = "Title Case Corrections",
            Width                 = 700,
            Height                = 400,
            MinWidth              = 500,
            MinHeight             = 200,
            Owner                 = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background            = (System.Windows.Media.Brush)FindResource("WindowBg"),
            ResizeMode            = ResizeMode.CanResizeWithGrip,
            ShowInTaskbar         = false
        };

        var outer = new Grid { Margin = new Thickness(12) };
        outer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        outer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new TextBlock
        {
            Text         = "The following movie folder names will be renamed on disk to correct their capitalisation. Uncheck any you want to leave unchanged, then click Apply. Click Cancel to skip all renames.",
            Foreground   = (System.Windows.Media.Brush)FindResource("ForegroundColor"),
            FontSize     = 13,
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(header, 0);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var stack = new StackPanel();

        // Build checkbox list — each item shows "OldName → NewName"
        var checkBoxes = new List<(CheckBox Cb, FolderNode Node, string OldName, string NewName)>();
        foreach (var (node, oldName, newName) in proposals)
        {
            var cb = new CheckBox
            {
                IsChecked  = true,
                Margin     = new Thickness(0, 3, 0, 3),
                Foreground = (System.Windows.Media.Brush)FindResource("ForegroundColor"),
                FontSize   = 12
            };
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(new TextBlock
            {
                Text       = oldName,
                Foreground = (System.Windows.Media.Brush)FindResource("SubtleForeground"),
                FontSize   = 12,
                Margin     = new Thickness(0, 0, 6, 0)
            });
            panel.Children.Add(new TextBlock
            {
                Text       = "→",
                Foreground = (System.Windows.Media.Brush)FindResource("SubtleForeground"),
                FontSize   = 12,
                Margin     = new Thickness(0, 0, 6, 0)
            });
            panel.Children.Add(new TextBlock
            {
                Text       = newName,
                Foreground = (System.Windows.Media.Brush)FindResource("ForegroundColor"),
                FontSize   = 12,
                FontWeight = FontWeights.SemiBold
            });
            cb.Content = panel;
            stack.Children.Add(cb);
            checkBoxes.Add((cb, node, oldName, newName));
        }
        scroll.Content = stack;
        Grid.SetRow(scroll, 2);

        var btnPanel = new StackPanel
        {
            Orientation         = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var cancelBtn = new Button
        {
            Content = "Cancel",
            Width   = 80,
            Margin  = new Thickness(0, 0, 8, 0),
            Style   = (Style)FindResource("FlatButton")
        };
        var okBtn = new Button
        {
            Content   = "Apply",
            Width     = 80,
            Style     = (Style)FindResource("AccentButton"),
            IsDefault = true
        };
        btnPanel.Children.Add(cancelBtn);
        btnPanel.Children.Add(okBtn);
        ThemedDialog.UseArrowKeys(win, startOnButtons: true, cancelBtn, okBtn);
        Grid.SetRow(btnPanel, 4);

        outer.Children.Add(header);
        outer.Children.Add(scroll);
        outer.Children.Add(btnPanel);
        win.Content = outer;

        cancelBtn.Click += (_, _) => { win.DialogResult = false; win.Close(); };

        // Capture checked state before closing — accessing IsChecked on controls
        // after the window closes may return unexpected values.
        List<(FolderNode Node, string OldName, string NewName)>? toApply = null;

        okBtn.Click += (_, _) =>
        {
            toApply = checkBoxes
                .Where(x => x.Cb.IsChecked == true)
                .Select(x => (x.Node, x.OldName, x.NewName))
                .ToList();
            win.DialogResult = true;
            win.Close();
        };

        if (win.ShowDialog() != true) return;
        if (toApply == null || toApply.Count == 0) return;

        // Apply checked renames
        foreach (var (node, oldName, newName) in toApply)
        {
            var oldPath = Path.Combine(rootPath, oldName);
            var newPath = Path.Combine(rootPath, newName);

            if (!Directory.Exists(oldPath)) continue;
            // On Windows paths are case-insensitive, so Directory.Exists(newPath)
            // returns true even when oldPath and newPath differ only in case.
            // Only skip if newPath exists AND is genuinely different from oldPath.
            if (Directory.Exists(newPath) &&
                !oldPath.Equals(newPath, StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                // Windows is case-insensitive so Directory.Move fails when source
                // and destination differ only in case. Use a temp name as an
                // intermediate step to force the rename through.
                if (oldPath.Equals(newPath, StringComparison.OrdinalIgnoreCase))
                {
                    var tempPath = newPath + "_tmp_rename_";
                    Directory.Move(oldPath, tempPath);
                    Directory.Move(tempPath, newPath);
                }
                else
                {
                    Directory.Move(oldPath, newPath);
                }
                node.DisplayName = newName;
                node.FolderPath  = newName;
                node.HasYearWarning = !YearPattern.IsMatch(newName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not rename folder:\n{oldName} → {newName}\n{ex.Message}",
                    "Rename Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    // ── Resolution Append ─────────────────────────────────────────────
    // Probes main title .mkv files (those matching the folder name) with
    // ffprobe and appends the resolution label if one is not already present.
    // Runs async so the UI stays responsive during probing.
    private async void ApplyResolutionAppendAsync(string rootPath, List<FolderNode> movieNodes)
    {
        var verifyAlways = AppSettings.Instance.ResolutionVerifyAlways;

        foreach (var node in movieNodes)
        {
            var folderName = node.FolderPath;
            var folderPath = Path.Combine(rootPath, folderName);

            try
            {
                var files = Directory.GetFiles(folderPath, "*.mkv");

                foreach (var filePath in files)
                {
                    var fileName    = Path.GetFileName(filePath);
                    var nameNoExt   = Path.GetFileNameWithoutExtension(fileName);

                    // Strip resolution suffixes and edition tags to get the
                    // bare title for comparison against the folder name.
                    var stripped = ResolutionSuffix.Replace(nameNoExt, "");
                    stripped = Regex.Replace(stripped, @"\s*\{edition-[^}]+\}", "",
                        RegexOptions.IgnoreCase).Trim();

                    // Only process files whose bare title matches the folder name.
                    // Strip the year from both sides before comparing so that a
                    // deliberate year mismatch (e.g. during testing) does not
                    // prevent the resolution check from running.
                    var strippedTitle      = YearPattern.Replace(stripped,      "").Trim();
                    var folderNameNoYear   = YearPattern.Replace(folderName.Trim(), "").Trim();
                    if (!strippedTitle.Equals(folderNameNoYear,
                        StringComparison.OrdinalIgnoreCase)) continue;

                    // Skip if resolution already present and verify-always is off
                    var hasResolution = ResolutionSuffix.IsMatch(nameNoExt);
                    if (hasResolution && !verifyAlways) continue;

                    // Probe the file to get pixel height
                    var probe = await FfprobeService.ProbeFileAsync(filePath);
                    var video = probe.RemuxVideo.FirstOrDefault();
                    if (video == null) continue;

                    var label = ResolutionLabel.For(video.Resolution);
                    if (string.IsNullOrEmpty(label)) continue;

                    // If verifying always and resolution already matches, skip
                    if (hasResolution)
                    {
                        var existingMatch = ResolutionSuffix.Match(nameNoExt);
                        if (existingMatch.Success &&
                            existingMatch.Value.TrimStart('-')
                                .Equals(label, StringComparison.OrdinalIgnoreCase))
                            continue;

                        // Mismatch — existing label differs from what ffprobe reports.
                        var existingLabel = existingMatch.Success
                            ? existingMatch.Value.TrimStart('-')
                            : "unknown";

                        if (!AppSettings.Instance.AutoCorrectResolutionMismatch)
                        {
                            // Flag the leaf with an orange warning — user fixes manually.
                            var leaf = FindLeafByFileName(fileName);
                            if (leaf != null)
                            {
                                leaf.HasResolutionMismatch     = true;
                                leaf.ResolutionMismatchTooltip =
                                    $"Resolution mismatch: filename says {existingLabel}, ffprobe reports {label}";
                            }
                            continue;
                        }
                        // Auto-correct — fall through to rename below.
                    }

                    // Build new filename: insert resolution before edition tag if present
                    string newNameNoExt;
                    var editionMatch = Regex.Match(nameNoExt,
                        @"(\s*\{edition-[^}]+\})$", RegexOptions.IgnoreCase);

                    if (editionMatch.Success)
                    {
                        // Insert before edition: "Title (Year) {edition-X}" →
                        //                        "Title (Year) {edition-X}-1080p"
                        // Per Plex docs edition comes before resolution suffix
                        newNameNoExt = nameNoExt + "-" + label;
                    }
                    else
                    {
                        // Strip any existing resolution suffix first if verify-always
                        var bare = hasResolution
                            ? ResolutionSuffix.Replace(nameNoExt, "")
                            : nameNoExt;
                        newNameNoExt = bare + "-" + label;
                    }

                    var newFileName = newNameNoExt + ".mkv";
                    var newFilePath = Path.Combine(folderPath, newFileName);

                    if (File.Exists(newFilePath)) continue;

                    try
                    {
                        File.Move(filePath, newFilePath);
                        RenameSettingsFiles(rootPath, folderName, fileName, newFileName);

                        // Update the leaf to reflect the corrected filename in the UI.
                        var renamedLeaf = FindLeafByFileName(fileName);
                        if (renamedLeaf != null)
                        {
                            renamedLeaf.FileName              = newFileName;
                            renamedLeaf.DisplayName           = newNameNoExt;
                            renamedLeaf.HasResolutionMismatch = false;
                        }
                        else if (Titles().SelectMany(title => title.Parts)
                                         .FirstOrDefault(p => p.FileName == fileName) is { } renamedPart)
                        {
                            renamedPart.FileName = newFileName;
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            $"Could not append resolution to:\n{fileName}\n{ex.Message}",
                            "Resolution Append Failed",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch { /* Skip folders we cannot read */ }
        }
    }

    // Searches FileTree.Items for a FileLeafNode matching the given filename.
    // Checks root-level leaves first, then children of FileGroupNodes.
    private FileLeafNode? FindLeafByFileName(string fileName) =>
        Titles().FirstOrDefault(leaf => leaf.FileName == fileName);

    // Renames matching settings records in both Remux and Transcode
    // folders when a .mkv file is renamed. Shared by title case and
    // resolution append rename operations.
    private void RenameSettingsFiles(
        string rootPath, string folderName,
        string oldFileName, string newFileName)
    {
        // The file may be part of a joined title, or split.
        JoinedTitles.RenamePart(rootPath, folderName, oldFileName, newFileName);
        SplitTitles.Rename(rootPath, folderName, oldFileName, newFileName);

        var oldRecord = Path.GetFileNameWithoutExtension(oldFileName) + FileSettings.Extension;
        var newRecord = Path.GetFileNameWithoutExtension(newFileName) + FileSettings.Extension;

        foreach (var mode in new[] { "Remux", "Transcode" })
        {
            var settingsDir = Path.Combine(rootPath, mode, folderName);
            var oldRecordPath  = Path.Combine(settingsDir, oldRecord);
            var newRecordPath  = Path.Combine(settingsDir, newRecord);

            if (!File.Exists(oldRecordPath)) continue;

            try
            {
                // Windows is case-insensitive — two-step rename needed for case-only changes.
                if (newRecord.Equals(oldRecord, StringComparison.OrdinalIgnoreCase))
                {
                    var tempPath = oldRecordPath + "_tmp_rename_";
                    File.Move(oldRecordPath, tempPath);
                    File.Move(tempPath, newRecordPath);
                }
                else
                {
                    File.Move(oldRecordPath, newRecordPath);
                }
            }
            catch { /* Best effort — don't block the rename */ }
        }
    }

    // ── Folder selected → populate the TreeView ──────────────────────
    // Handles selection of both FolderNode (movie) and SeasonNode (TV season).
    // ShowNode clicks are ignored — user must select a season.
    private void FolderList_SelectedItemChanged(object sender,
        RoutedPropertyChangedEventArgs<object> e)
    {
        // Determine the folder path relative to input directory
        string? folderPath = e.NewValue switch
        {
            FolderNode f  => f.FolderPath,
            SeasonNode s  => s.FolderPath,
            _             => null   // ShowNode or anything else — ignore
        };

        // TV season files should never show the year warning — episode filenames
        // don't follow the "Title (YYYY)" movie naming convention.
        var isTvSeason = e.NewValue is SeasonNode;

        if (folderPath == null) return;

        _selectedMovieFolder = folderPath;
        FileTree.Items.Clear();
        ClearTrackTables();
        HideSelectedFileBar();

        var fullFolderPath = Path.Combine(_inputDirectory, folderPath);

        // Silently apply title case to the folder's .mkv files before building the tree so the corrected names are displayed.
        if (!_isTranscodeMode && AppSettings.Instance.TitleCaseEnabled)
            ApplyFileTitleCase(fullFolderPath, folderPath, isTvSeason);

        // Run resolution check on the selected movie folder.
        // TV seasons are excluded — resolution append is movies only.
        if (!_isTranscodeMode &&
            AppSettings.Instance.ResolutionAppendEnabled &&
            e.NewValue is FolderNode selectedMovieNode)
        {
            ApplyResolutionAppendAsync(_inputDirectory, new List<FolderNode> { selectedMovieNode });
        }

        ListFiles(folderPath, isTvSeason);
    }

    // Fills the file tree with the folder's titles: its .mkv files, and in
    // Remux its joined titles (JoinedTitles) and split ones (SplitTitles).
    private void ListFiles(string folderPath, bool isTvSeason)
    {
        FileTree.Items.Clear();
        try
        {
            foreach (var (fileName, parts, newFiles) in JoinedTitles.List(_inputDirectory, folderPath, _isTranscodeMode))
            {
                var nameNoExt = Path.GetFileNameWithoutExtension(fileName);

                // Determine the category by splitting on the LAST dash.
                var lastDash = nameNoExt.LastIndexOf('-');

                string? category = null;
                string displayName = nameNoExt;

                if (lastDash > 0)
                {
                    var suffix = nameNoExt.Substring(lastDash + 1);

                    if (KnownCategories.Contains(suffix))
                    {
                        category    = suffix.ToLowerInvariant();
                        displayName = nameNoExt.Substring(0, lastDash);
                    }
                }

                // Check if a settings record already exists for this file.
                // For TV: folderPath is "Show\Season 01" so the settings path
                // mirrors that structure under the Remux/Transcode folder.
                // A record saved for the other GPU, or one that can't be
                // read, shows the file red (FileSettings.Problem reads the
                // record only, no ffprobe).
                var settingsPath = FileSettings.PathFor(_inputDirectory, _isTranscodeMode, folderPath, fileName);
                var hasSettings  = File.Exists(settingsPath);

                var leaf = new FileLeafNode
                {
                    DisplayName    = displayName,
                    FileName       = fileName,
                    GroupKey       = category,
                    HasSettings    = hasSettings,
                    // Only flag year warning on movie main-title files (no category suffix).
                    // TV episode files under a SeasonNode are exempt — they don't follow
                    // the "Title (YYYY)" movie naming convention.
                    HasYearWarning = !isTvSeason && category == null && !YearPattern.IsMatch(nameNoExt)
                };
                foreach (var part in parts)
                {
                    var node = new FilePartNode { Title = leaf, FileName = part.File };
                    node.SetCuts(part.Start, part.End);
                    leaf.Rows.Add(node);
                }
                foreach (var part in newFiles)
                    leaf.Rows.Add(new SplitFileNode(leaf, part.File, part.Start, part.LeftOut));
                leaf.ShowSplitTimes();
                leaf.IsExpanded = leaf.HasRows;
                MarkSettingsProblem(leaf, hasSettings ? FileSettings.Problem(settingsPath, _isTranscodeMode) : null);

                if (category == null)
                {
                    FileTree.Items.Insert(0, leaf);
                }
                else
                {
                    var group = FindOrCreateGroup(category);
                    group.Children.Add(leaf);
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not read folder:\n{ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // Finds an existing group node in the TreeView by category key,
    // or creates a new one if it doesn't exist yet.
    // e.g. FindOrCreateGroup("deleted") returns the "Deleted" group node.
    private FileGroupNode FindOrCreateGroup(string categoryKey)
    {
        // Search existing top-level items for a matching group node
        foreach (var item in FileTree.Items)
        {
            // "is FileGroupNode g" — pattern match that also assigns to g
            // In VB.NET: If TypeOf item Is FileGroupNode Then Dim g = CType(item, FileGroupNode)
            if (item is FileGroupNode g && g.CategoryKey == categoryKey)
                return g;
        }

        // Not found — create it with a capitalised display name
        // e.g. "deleted" → "Deleted"
        // char.ToUpper converts first char, the rest stays the same via Substring(1)
        var displayName = char.ToUpper(categoryKey[0]) + categoryKey.Substring(1);

        var newGroup = new FileGroupNode
        {
            DisplayName = displayName,
            CategoryKey = categoryKey
        };

        FileTree.Items.Add(newGroup);
        return newGroup;
    }

    // ── File selected in TreeView → populate tracks ──────────────────
    // "async void" is the correct signature for WPF event handlers that
    // need to use await. Normally async methods return Task, but event
    // handlers must return void — this is the one accepted exception.
    // In VB.NET: Async Sub FileTree_SelectedItemChanged(...)
    private async void FileTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        // If a GROUP node was clicked, expand it and select its first child.
        // This way the user never needs to click twice — once to expand,
        // once to select a file.
        if (e.NewValue is FileGroupNode group)
        {
            if (group.Children.Count == 0) return;

            // Find the TreeViewItem container for this group node.
            // In WPF, the visual TreeViewItem is separate from the data object
            // (FileGroupNode). ItemContainerGenerator bridges the two.
            // In VB.NET terms: it's like finding the TreeNode that wraps our data object.
            var groupContainer = FileTree.ItemContainerGenerator
                .ContainerFromItem(group) as TreeViewItem;

            if (groupContainer == null) return;

            // Expand the group so its children are visible
            groupContainer.IsExpanded = true;

            // Now select the first child leaf.
            // We must call UpdateLayout() first because the child TreeViewItem
            // containers don't exist in the visual tree until after expansion
            // is rendered. Without this, ContainerFromItem returns null.
            groupContainer.UpdateLayout();

            var firstChild = group.Children[0];
            var childContainer = groupContainer.ItemContainerGenerator
                .ContainerFromItem(firstChild) as TreeViewItem;

            if (childContainer != null)
                childContainer.IsSelected = true;

            // The IsSelected = true above will fire SelectedItemChanged again
            // with the leaf node, which will populate the tracks.
            return;
        }

        ClearMarks();

        // A joined or split title and its rows share the title's tracks. Moving
        // between them leaves the tables, and any choices not saved yet, as they are.
        if (TitleOf(e.NewValue) is not { } leaf || TitleOf(e.OldValue) == leaf) return;

        // Remux View Command is only offered when the file has saved settings.
        ViewRemuxCommandBtn.IsEnabled = leaf.HasSettings;

        var fullPath = Path.Combine(_inputDirectory, _selectedMovieFolder, leaf.SourceFiles[0]);
        ShowSelectedFileBar(Path.GetFileNameWithoutExtension(leaf.FileName));

        await PopulateTracksForFileAsync(fullPath);
    }

    // Shows the selected file bar with the given filename
    private void ShowSelectedFileBar(string fileNameNoExt)
    {
        SelectedFileLabel.Text    = $"{fileNameNoExt} Details:";
        SelectedFileBar.Visibility = Visibility.Visible;
    }

    private void HideSelectedFileBar()
    {
        SelectedFileBar.Visibility = Visibility.Collapsed;
        SelectedFileLabel.Text     = "";
    }

    // ── Track population via ffprobe ─────────────────────────────────
    // Calls FfprobeService to probe the file, then populates all six
    // track collections from the result. The "await" means the UI stays
    // responsive while ffprobe runs — no frozen window.
    //
    // "async Task" (not async void) because this is a helper method, not
    // an event handler directly. Only event handlers use async void.
    private async Task PopulateTracksForFileAsync(string fullPath)
    {
        ClearTrackTables();

        try
        {
            var result = await FfprobeService.ProbeFileAsync(fullPath);

            // Populate Remux tracks
            foreach (var t in result.RemuxVideo)    RemuxVideoTracks.Add(t);
            foreach (var t in result.RemuxAudio)
            {
                // Wire IsSelected changes to re-evaluate drag availability.
                // Drag reorder only makes sense when 2+ tracks are selected.
                t.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(RemuxAudioTrack.IsSelected))
                        UpdateAudioDragState();
                };
                RemuxAudioTracks.Add(t);
            }
            foreach (var t in result.RemuxSubtitle) RemuxSubtitleTracks.Add(t);

            // Populate Transcode tracks
            foreach (var t in result.TranscodeVideo)    TranscodeVideoTracks.Add(t);
            foreach (var t in result.TranscodeAudio)    TranscodeAudioTracks.Add(t);
            foreach (var t in result.TranscodeSubtitle) TranscodeSubtitleTracks.Add(t);

            // Disable Burn checkboxes when burn cannot be applied —
            // DoVi (stream-copy path) or Intel QSV (NPP not supported).
            var burnEnabled = !(TranscodeVideoTracks.FirstOrDefault()?.HasDoVi == true) &&
                              !AppSettings.Instance.GpuVendor.Equals(
                                  "Intel", StringComparison.OrdinalIgnoreCase);
            if (!burnEnabled)
            {
                foreach (var t in TranscodeSubtitleTracks)
                {
                    t.BurnEnabled = false;
                    t.Burn        = false;
                }
            }

            RefreshVideoWarningColumn();
            RefreshInterlacedColumn();

            // If a settings file exists for this file, load it to restore
            // previously saved track selections and order.
            if (SelectedTitle is { } leaf)
                LoadSettingsForFile(leaf);

            // ── Auto-select single audio track ────────────────────────
            // If there is exactly one audio track and no settings were loaded
            // (i.e. the track is still unselected), select it automatically.
            // We only do this for a single track — more than one requires the
            // user to make an explicit choice to avoid unintended selections.
            if (RemuxAudioTracks.Count == 1 && !RemuxAudioTracks[0].IsSelected)
                RemuxAudioTracks[0].IsSelected = true;

            // Set initial drag state based on how many tracks are selected.
            // The PropertyChanged wires above keep this current as the user
            // checks and unchecks tracks.
            UpdateAudioDragState();
        }
        catch (InvalidOperationException)
        {
            MessageBox.Show(
                "There was an issue with FFprobe. Please check the path in Preferences.",
                "FFprobe Error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not read track information:\n{ex.Message}",
                "FFprobe Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ── Load saved settings for a file ───────────────────────────────
    // Reads the file's settings record (FileSettings) and sets the track
    // tables from it. A record saved for the other GPU, one that can't be
    // read, or one naming tracks the file doesn't have leaves the file red
    // with the reason as its tooltip; it won't run until saved again
    // (Andy, 2026-11-29). The tracks that do match are applied.
    private void LoadSettingsForFile(FileLeafNode leaf)
    {
        var path = FileSettings.PathFor(_inputDirectory, _isTranscodeMode, _selectedMovieFolder, leaf.FileName);
        List<string> missing;
        string? problem = null;

        try
        {
            if (_isTranscodeMode)
            {
                if (FileSettings.Read<TranscodeSettings>(path) is not { } record) return;
                missing = FileSettings.ApplyTranscode(
                    record, TranscodeVideoTracks.FirstOrDefault(), TranscodeAudioTracks, TranscodeSubtitleTracks);
                problem = FileSettings.VendorProblem(record);
                ShowSettingsDifferences(record);
            }
            else
            {
                if (FileSettings.Read<RemuxSettings>(path) is not { } record) return;
                missing = FileSettings.ApplyRemux(record, RemuxAudioTracks, RemuxSubtitleTracks);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            MarkSettingsProblem(leaf, $"The settings file could not be read: {ex.Message}");
            return;
        }

        if (missing.Count > 0)
        {
            var text = "The saved settings name tracks this file doesn't have:\n" +
                       string.Join("\n", missing) +
                       "\n\nThe tracks that match were applied. Save the settings again to run it.";
            problem = problem == null ? text : problem + "\n\n" + text;
            MessageBox.Show(this, text, "Settings Don't Match", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        MarkSettingsProblem(leaf, problem);
    }

    // Colours a file by its settings: red with the reason as its tooltip
    // when they can't be used as they stand, green when it has settings,
    // plain when it has none.
    private static void MarkSettingsProblem(FileLeafNode leaf, string? problem)
    {
        leaf.SettingsProblem = problem ?? "";
        leaf.Background = problem != null ? SettingsProblemBrush
                        : leaf.HasSettings ? System.Windows.Media.Brushes.Green
                        : System.Windows.Media.Brushes.Transparent;
    }

    private static readonly System.Windows.Media.Brush SettingsProblemBrush =
        new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE5, 0x39, 0x35));

    // ── Settings mismatch detection ───────────────────────────────────
    // Compares a Transcode record with Preferences: the Preset field turns
    // amber when the saved preset differs from the default, and the Warning
    // column appears when the saved quality flags differ from the active
    // vendor's flags (compared as "-flag value" pairs, in any order).
    // DoVi streams are exempt — preset and quality flags don't apply to the
    // copy-only path.
    private void ShowSettingsDifferences(TranscodeSettings record)
    {
        var video = TranscodeVideoTracks.FirstOrDefault();
        if (video != null && !video.HasDoVi)
        {
            var defaultPreset = AppSettings.Instance.DefaultPreset ?? "";
            video.PresetMismatch = !string.IsNullOrWhiteSpace(defaultPreset) &&
                !video.Preset.Equals(defaultPreset, StringComparison.OrdinalIgnoreCase);

            video.QualityFlagsMismatch = !ParseFlagPairs(record.QualityFlags)
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
                .SetEquals(ParseFlagPairs(FileSettings.CurrentQualityFlags()));
        }

        RefreshVideoWarningColumn();
        RefreshInterlacedColumn();
    }

    // Parses a quality flags string into "-flag value" pairs.
    // e.g. "-cq 19 -spatial-aq 1 -aq-strength 10"
    //   → ["-cq 19", "-spatial-aq 1", "-aq-strength 10"]
    // Splits on flag boundaries (tokens starting with '-'), grouping
    // each flag with its immediately following value token.
    // Standalone flags with no value (e.g. boolean switches) are kept as-is.
    private static List<string> ParseFlagPairs(string flagString)
    {
        var pairs  = new List<string>();
        var tokens = flagString.Trim().Split(' ',
            StringSplitOptions.RemoveEmptyEntries);

        for (int i = 0; i < tokens.Length; i++)
        {
            if (!tokens[i].StartsWith("-")) continue;

            // If the next token exists and is not itself a flag, it's the value
            if (i + 1 < tokens.Length && !tokens[i + 1].StartsWith("-"))
            {
                pairs.Add($"{tokens[i]} {tokens[i + 1]}");
                i++; // skip the value token
            }
            else
            {
                pairs.Add(tokens[i]);
            }
        }

        return pairs;
    }

    // Adds or removes the Warning column in TranscodeVideoList based on whether
    // any video track has QualityFlagsMismatch = true.
    // The column is added dynamically so it only appears when relevant.
    private void RefreshVideoWarningColumn()
    {
        if (TranscodeVideoList.View is not GridView gv) return;

        const string warningHeader = "Warning";
        var existing = gv.Columns.FirstOrDefault(c =>
            c.Header?.ToString() == warningHeader);

        var hasMismatch = TranscodeVideoTracks.Any(t => t.QualityFlagsMismatch);

        if (hasMismatch && existing == null)
        {
            // Add the Warning column dynamically
            var col = new GridViewColumn
            {
                Header = warningHeader,
                Width  = 260
            };

            var template = new DataTemplate();
            var factory  = new FrameworkElementFactory(typeof(TextBlock));
            factory.SetValue(TextBlock.TextProperty,
                "NVENC Quality Flags differ from App Settings");
            factory.SetValue(TextBlock.ForegroundProperty,
                new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(0xFF, 0xC1, 0x07)));
            factory.SetValue(TextBlock.FontSizeProperty, 11.0);
            factory.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            factory.SetValue(TextBlock.VisibilityProperty,
                new System.Windows.Data.Binding("QualityFlagsMismatch")
                {
                    Converter = new BooleanToVisibilityConverter()
                });

            template.VisualTree = factory;
            col.CellTemplate    = template;
            gv.Columns.Add(col);
        }
        else if (!hasMismatch && existing != null)
        {
            gv.Columns.Remove(existing);
        }
    }

    // Adds or removes the Interlaced column in TranscodeVideoList based on whether
    // any video track has IsInterlaced = true.
    // The column is added dynamically so it only appears when relevant.
    private void RefreshInterlacedColumn()
    {
        if (TranscodeVideoList.View is not GridView gv) return;

        const string interlacedHeader = "Notice";
        var existing = gv.Columns.FirstOrDefault(c =>
            c.Header?.ToString() == interlacedHeader);

        var hasInterlaced = TranscodeVideoTracks.Any(t => t.IsInterlaced);

        if (hasInterlaced && existing == null)
        {
            var col = new GridViewColumn
            {
                Header = interlacedHeader,
                Width  = 90
            };

            var template = new DataTemplate();
            var factory  = new FrameworkElementFactory(typeof(TextBlock));
            factory.SetValue(TextBlock.TextProperty, "Interlaced");
            factory.SetValue(TextBlock.ForegroundProperty,
                new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(0x9B, 0x59, 0xB6)));
            factory.SetValue(TextBlock.FontSizeProperty, 11.0);
            factory.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            factory.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Center);
            factory.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            factory.SetValue(TextBlock.VisibilityProperty,
                new System.Windows.Data.Binding("IsInterlaced")
                {
                    Converter = new BooleanToVisibilityConverter()
                });

            template.VisualTree = factory;
            col.CellTemplate    = template;
            gv.Columns.Add(col);
        }
        else if (!hasInterlaced && existing != null)
        {
            gv.Columns.Remove(existing);
        }
    }

    private void ClearTrackTables()
    {
        RemuxVideoTracks.Clear();
        RemuxAudioTracks.Clear();
        RemuxSubtitleTracks.Clear();
        TranscodeVideoTracks.Clear();
        TranscodeAudioTracks.Clear();
        TranscodeSubtitleTracks.Clear();

        // Remove the Warning and Interlaced columns if showing for the previous file.
        RefreshVideoWarningColumn();
        RefreshInterlacedColumn();

        // Disable drag until tracks are loaded and 2+ are selected.
        if (RemuxAudioList != null)
            RemuxAudioList.AllowDrop = false;
    }

    // ── Audio drag state ─────────────────────────────────────────────
    // Drag reorder only makes sense when 2 or more audio tracks are selected.
    // Called after track population, after settings load, and whenever
    // IsSelected changes on any RemuxAudioTrack.
    private void UpdateAudioDragState()
    {
        var selectedCount = RemuxAudioTracks.Count(t => t.IsSelected);
        var dragEnabled   = selectedCount >= 2;
        RemuxAudioList.AllowDrop = dragEnabled;
        // Show the tooltip only when drag is disabled — once 2+ tracks are
        // selected it disappears since the feature is now available.
        RemuxAudioList.ToolTip = dragEnabled
            ? null
            : "Select 2 or more tracks to enable reordering";
    }

    // These three handlers work together:
    // 1. PreviewMouseLeftButtonDown — record which row the drag started on
    // 2. PreviewMouseMove — once mouse moves far enough, start the drag
    // 3. Drop — reorder the collection when the row is dropped

    private void AudioList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        => StartDragCapture(RemuxAudioList, e);

    private void AudioList_PreviewMouseMove(object sender, MouseEventArgs e)
        => HandleDragMove(RemuxAudioList, e);

    private void AudioList_Drop(object sender, DragEventArgs e)
        => HandleDrop(RemuxAudioList, RemuxAudioTracks, e);

    private void AudioList_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        => ToggleRowSelection<RemuxAudioTrack>(RemuxAudioList, e);

    // ── Drag and drop for Subtitle ListView ─────────────────────────
    private void SubtitleList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        => StartDragCapture(RemuxSubtitleList, e);

    private void SubtitleList_PreviewMouseMove(object sender, MouseEventArgs e)
        => HandleDragMove(RemuxSubtitleList, e);

    private void SubtitleList_Drop(object sender, DragEventArgs e)
        => HandleDrop(RemuxSubtitleList, RemuxSubtitleTracks, e);

    private void SubtitleList_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        => ToggleRowSelection<RemuxSubtitleTrack>(RemuxSubtitleList, e);

    // ── Right-click on subtitle row: select first, then let the
    // attached ContextMenu open. WPF doesn't auto-select on right-click
    // for ListView, so without this the context menu would act on
    // whatever was previously selected (or nothing). We walk up from
    // the hit element to the ListViewItem and flip its IsSelected.
    private void RemuxSubtitleList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var hit  = RemuxSubtitleList.InputHitTest(e.GetPosition(RemuxSubtitleList)) as DependencyObject;
        var item = FindAncestor<ListViewItem>(hit);
        if (item != null)
            item.IsSelected = true;
    }

    // ── Edit Title… context menu handler ─────────────────────────────
    // Opens the shared rename-style dialog seeded with the current
    // title. On OK the bound row's Title property is updated, which
    // the ListView picks up via INotifyPropertyChanged. An empty
    // result clears the title (CommandBuilder skips empty titles).
    private void EditSubtitleTitle_Click(object sender, RoutedEventArgs e)
    {
        if (RemuxSubtitleList.SelectedItem is not RemuxSubtitleTrack track)
            return;

        var newTitle = ShowEditTitleDialog(track.Title);
        if (newTitle == null) return; // cancelled

        track.Title = newTitle;
    }

    // ── Drag and drop implementation ─────────────────────────────────

    // Toggles IsSelected on a track when the user clicks a row.
    // Uses reflection to access IsSelected since it is defined on each
    // subclass rather than the shared ObservableBase.
    // Only fires if _dragFromIndex is still set (i.e. no drag occurred —
    // HandleDrop resets it to -1 after a completed drag).
    private void ToggleRowSelection<T>(ListView list, MouseButtonEventArgs e) where T : class
    {
        var hit  = list.InputHitTest(e.GetPosition(list)) as DependencyObject;
        var item = FindAncestor<ListViewItem>(hit);
        if (item?.DataContext is not T track) return;

        // _dragFromIndex >= 0 means StartDragCapture fired but no drag occurred.
        // Reset it and toggle IsSelected.
        if (_dragFromIndex < 0) return;
        _dragFromIndex = -1;

        var prop = typeof(T).GetProperty("IsSelected");
        if (prop == null) return;
        var current = (bool)(prop.GetValue(track) ?? false);
        prop.SetValue(track, !current);
    }

    // Records the row index that the mouse button went down on.
    // Uses HitTest to find which item is under the mouse pointer.
    private void StartDragCapture(ListView list, MouseButtonEventArgs e)
    {
        // If drag is disabled for this list (e.g. fewer than 2 audio tracks
        // selected), don't capture — let normal click handling proceed.
        if (!list.AllowDrop) return;

        // VisualTreeHelper.HitTest finds whatever visual element is under
        // the mouse. We walk up the visual tree to find the ListViewItem.
        var hit = list.InputHitTest(e.GetPosition(list)) as DependencyObject;

        // If the click landed on a CheckBox, do not start drag capture.
        // This lets the CheckBox handle its own click and toggle normally.
        // Without this check, the drag handler captures the mouse first and
        // the CheckBox never sees the click.
        if (FindAncestor<CheckBox>(hit) != null) return;

        var item = FindAncestor<ListViewItem>(hit);
        if (item == null) return;

        _dragFromIndex  = list.Items.IndexOf(item.DataContext);
        _dragSourceList = list;
    }

    // Starts the actual drag operation once the mouse has moved more than
    // the system-defined minimum drag distance.
    private void HandleDragMove(ListView list, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (_dragFromIndex < 0 || _dragSourceList != list) return;

        // SystemParameters.MinimumHorizontalDragDistance / MinimumVerticalDragDistance
        // are the minimum distances the mouse must move before a drag is initiated.
        // This prevents accidental drags when the user just clicks.
        var pos = e.GetPosition(list);
        if (Math.Abs(pos.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(pos.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        // DoDragDrop initiates the drag. We pass the index as the data payload.
        // DragDropEffects.Move tells Windows this is a move, not a copy.
        DragDrop.DoDragDrop(list, _dragFromIndex, DragDropEffects.Move);
    }

    // Handles the drop by moving the item in the underlying collection.
    // Because the collection is an ObservableCollection, the ListView
    // automatically updates to reflect the new order.
    //
    // The generic <T> parameter means this one method works for both
    // audio tracks and subtitle tracks without duplicating code.
    // In VB.NET you would need a separate Sub for each type.
    private void HandleDrop<T>(ListView list, ObservableCollection<T> collection, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(int))) return;

        var fromIndex = (int)e.Data.GetData(typeof(int));

        // Find which row the item was dropped onto using HitTest
        var hit  = list.InputHitTest(e.GetPosition(list)) as DependencyObject;
        var item = FindAncestor<ListViewItem>(hit);

        int toIndex;
        if (item != null)
        {
            toIndex = list.Items.IndexOf(item.DataContext);
        }
        else
        {
            // Drop landed outside the list bounds (above or below all rows).
            // Get the drop Y position relative to the list.
            var dropY = e.GetPosition(list).Y;

            // If above the top of the list, move to first position.
            // If below the last row (or anywhere else out of bounds), move to last.
            toIndex = dropY < 0 ? 0 : collection.Count - 1;
        }

        if (fromIndex < 0 || toIndex < 0 || fromIndex == toIndex) return;

        // Move the item in the collection.
        // ObservableCollection.Move(oldIndex, newIndex) does exactly what we need.
        // The UI updates automatically because ObservableCollection fires
        // a CollectionChanged event that the ListView is bound to.
        collection.Move(fromIndex, toIndex);

        _dragFromIndex  = -1;
        _dragSourceList = null;
    }

    // Walks up the WPF visual tree to find the nearest ancestor of type T.
    // Used to find the ListViewItem that contains the element the mouse hit.
    // "where T : DependencyObject" constrains T to WPF visual elements.
    private static T? FindAncestor<T>(DependencyObject? element) where T : DependencyObject
    {
        while (element != null)
        {
            if (element is T target) return target;
            // VisualTreeHelper.GetParent walks one level up the visual tree
            element = System.Windows.Media.VisualTreeHelper.GetParent(element);
        }
        return null;
    }

    // ── Bottom button handlers ───────────────────────────────────────
    private void Play_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedFilePath();
        if (path == null) return;

        if (SelectedTitle is { IsSplit: true } split)
        {
            var row = FileTree.SelectedItem as SplitFileNode;
            PlayWindow.Play(this, path, SplitCuts(split, row), row?.Start ?? 0);
            return;
        }

        // A part of a joined title can have its start and end cut off.
        var part = FileTree.SelectedItem as FilePartNode ?? SelectedTitle?.Parts.FirstOrDefault();
        var (inputDirectory, folder) = (_inputDirectory, _selectedMovieFolder);
        PlayWindow.Play(this, path, part == null
            ? null
            : [new PlayCut("Cut everything before", "This picture is the first one kept",
                           Forward: true,  at => SetCut(inputDirectory, folder, part, isStart: true, at)),
               new PlayCut("Cut everything after", "This picture and what follows it are left out",
                           Forward: false, at => SetCut(inputDirectory, folder, part, isStart: false, at))]);
    }

    private void OpenInSubtitleEdit_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedFilePath();
        if (path == null) return;
        TryLaunch(AppSettings.Instance.SubtitleEdit_Path, path);
    }

    // ── Subtitle Burn checkbox ────────────────────────────────────────
    // Enforces single-track burn, blocks QSV, and validates NPP support
    // in the configured ffmpeg build before allowing the box to be checked.
    private void BurnSubtitle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox chk) return;
        if (chk.DataContext is not TranscodeSubtitleTrack clicked) return;

        // Only relevant when the user is checking (not unchecking).
        if (chk.IsChecked != true) return;

        // ── Block DoVi ───────────────────────────────────────────────
        // DoVi files use the stream-copy path — no encode, no filter chain.
        // Burn is meaningless and cannot be applied.
        if (TranscodeVideoTracks.FirstOrDefault()?.HasDoVi == true)
        {
            MessageBox.Show(
                "Subtitle burn cannot be applied to Dolby Vision files.\n" +
                "DoVi content is stream-copied and cannot pass through the encode pipeline.",
                "Burn Not Supported",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            chk.IsChecked = false;
            clicked.Burn  = false;
            return;
        }

        // ── Block QSV ────────────────────────────────────────────────
        if (AppSettings.Instance.GpuVendor.Equals(
                "Intel", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(
                "Subtitle burn is not supported with Intel QSV.\n" +
                "Switch to NVIDIA in Preferences to use this feature.",
                "Burn Not Supported",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            chk.IsChecked = false;
            clicked.Burn  = false;
            return;
        }

        // ── Enforce single burn track ─────────────────────────────────
        // Uncheck and disable all other subtitle tracks' Burn property.
        foreach (var track in TranscodeSubtitleTracks)
        {
            if (track != clicked)
                track.Burn = false;
        }
    }

    private void OpenFolderInExplorer_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_selectedMovieFolder)) return;
        var folderPath = Path.Combine(_inputDirectory, _selectedMovieFolder);
        System.Diagnostics.Process.Start("explorer.exe", folderPath);
    }

    // ── Right-click rename ───────────────────────────────────────────
    // Fired from the context menu on a FileLeafNode in the right-panel TreeView.
    // The ContextMenu is attached to the TextBlock inside the DataTemplate so we
    // retrieve the leaf via the sender's DataContext rather than FileTree.SelectedItem.
    private void RenameLeaf_Click(object sender, RoutedEventArgs e)
    {
        // Retrieve the leaf from the MenuItem's DataContext, walking up through
        // the ContextMenu to the TextBlock it was attached to.
        if (sender is not MenuItem menuItem) return;
        if (menuItem.DataContext is not FileLeafNode leaf)
        {
            // ContextMenu.PlacementTarget is the TextBlock (a FrameworkElement);
            // cast to FrameworkElement first to access DataContext.
            if (menuItem.Parent is ContextMenu cm &&
                cm.PlacementTarget is FrameworkElement fe &&
                fe.DataContext is FileLeafNode placementLeaf)
                leaf = placementLeaf;
            else
                return;
        }

        if (string.IsNullOrWhiteSpace(_inputDirectory) ||
            string.IsNullOrWhiteSpace(_selectedMovieFolder)) return;

        var oldFileName   = leaf.FileName;
        var oldNameNoExt  = Path.GetFileNameWithoutExtension(oldFileName);

        // ── Show rename dialog ────────────────────────────────────────
        var newNameNoExt = ShowRenameDialog(oldFileName);
        if (newNameNoExt == null) return; // user cancelled

        // Enforce .mkv extension: if the user's input already ends with .mkv
        // (case-insensitive) keep it, otherwise append it.
        var newFileName = newNameNoExt.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase)
            ? newNameNoExt
            : newNameNoExt + ".mkv";

        // No-op if the name hasn't changed at all (case-sensitive comparison so
        // that a case-only rename — e.g. "movie.mkv" → "Movie.mkv" — is allowed through).
        if (newFileName.Equals(oldFileName, StringComparison.Ordinal)) return;

        if (leaf.IsJoined)
        {
            RenameJoined(leaf, newFileName);
            return;
        }

        var folderPath   = Path.Combine(_inputDirectory, _selectedMovieFolder);
        var oldFilePath  = Path.Combine(folderPath, oldFileName);
        var newFilePath  = Path.Combine(folderPath, newFileName);

        // ── Validate ──────────────────────────────────────────────────
        if (!File.Exists(oldFilePath))
        {
            MessageBox.Show("The original file could not be found on disk.",
                "Rename Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Skip the conflict check for case-only renames — File.Exists is case-insensitive
        // on Windows and would always fire a false positive in that case.
        var isCaseOnlyRename = newFileName.Equals(oldFileName, StringComparison.OrdinalIgnoreCase);
        if (!isCaseOnlyRename && NameInUse(newFileName))
        {
            MessageBox.Show($"A file named \"{newFileName}\" already exists in this folder.",
                "Rename Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // ── Rename the .mkv file ──────────────────────────────────────
        try
        {
            // Windows is case-insensitive so File.Move fails when source
            // and destination differ only in case. Use a temp name first.
            if (isCaseOnlyRename)
            {
                var tempPath = oldFilePath + "_tmp_rename_";
                File.Move(oldFilePath, tempPath);
                File.Move(tempPath, newFilePath);
            }
            else
            {
                File.Move(oldFilePath, newFilePath);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not rename file:\n{ex.Message}",
                "Rename Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // ── Rename matching settings records ──────────────────────────
        // Check both Remux and Transcode settings folders regardless of
        // current mode — the file may have settings saved in both.
        var oldRecordName = oldNameNoExt + FileSettings.Extension;
        var newRecordName = Path.GetFileNameWithoutExtension(newFileName) + FileSettings.Extension;

        foreach (var modeFolder in new[] { "Remux", "Transcode" })
        {
            var settingsDir = Path.Combine(_inputDirectory, modeFolder, _selectedMovieFolder);
            var oldRecordPath  = Path.Combine(settingsDir, oldRecordName);
            var newRecordPath  = Path.Combine(settingsDir, newRecordName);

            if (File.Exists(oldRecordPath))
            {
                try
                {
                    File.Move(oldRecordPath, newRecordPath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"File renamed but could not rename {modeFolder} settings file:\n{ex.Message}",
                        "Settings Rename Warning",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        try
        {
            SplitTitles.Rename(_inputDirectory, _selectedMovieFolder, oldFileName, newFileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageDialog.Show(this, $"File renamed, but its split could not be:\n{ex.Message}", "Rename", DialogIcon.Warning);
        }

        ShowNewName(leaf, newFileName);
    }

    // Shows a title under its new name.
    private void ShowNewName(FileLeafNode leaf, string newFileName)
    {
        // Derive the new display name using the same logic as folder load:
        // split on the last dash, check if the suffix is a known category.
        leaf.FileName = newFileName;
        var newNameNoExtFinal = Path.GetFileNameWithoutExtension(newFileName);
        var lastDash  = newNameNoExtFinal.LastIndexOf('-');
        if (lastDash > 0)
        {
            var suffix = newNameNoExtFinal.Substring(lastDash + 1);
            leaf.DisplayName = KnownCategories.Contains(suffix)
                ? newNameNoExtFinal.Substring(0, lastDash)
                : newNameNoExtFinal;
        }
        else
        {
            leaf.DisplayName = newNameNoExtFinal;
        }

        // Update the selected file bar if this file is currently selected
        if (SelectedTitle == leaf)
            ShowSelectedFileBar(Path.GetFileNameWithoutExtension(newFileName));
    }

    // ── Joined titles ────────────────────────────────────────────────
    // Several files run as one (Andy, 2026-12-28; JoinedTitles). They are
    // picked as in Windows, with Ctrl or Shift, then right-click, Join.

    // The titles in the file tree, in the order shown.
    private IEnumerable<FileLeafNode> Titles() =>
        FileTree.Items.Cast<FileTreeNode>().SelectMany(node => node switch
        {
            FileGroupNode group => group.Children,
            FileLeafNode leaf   => [leaf],
            _                   => Enumerable.Empty<FileLeafNode>(),
        });

    // The title a tree node stands for: itself, or the one its row is under.
    private static FileLeafNode? TitleOf(object? node) => node switch
    {
        FileLeafNode leaf => leaf,
        FilePartNode part => part.Title,
        SplitFileNode row => row.Title,
        _                 => null,
    };

    private FileLeafNode? SelectedTitle => TitleOf(FileTree.SelectedItem);

    private void ClearMarks()
    {
        foreach (var title in Titles()) title.IsMarked = false;
    }

    // Ctrl adds or removes the clicked file, Shift takes every file from the
    // selected one to it. Neither changes which file's tracks are shown. A
    // plain click goes on to the tree and ends the pick.
    private void FileTree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var ctrl  = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (_isTranscodeMode || !(ctrl || shift))
        {
            ClearMarks();
            return;
        }

        var row = FindAncestor<TreeViewItem>(e.OriginalSource as DependencyObject);
        if (row?.DataContext is not FileLeafNode clicked) return;
        e.Handled = true;

        var selected = SelectedTitle;
        if (shift && selected != null)
        {
            // Files in a closed group can't be seen, so they aren't taken.
            var shown = FileTree.Items.Cast<FileTreeNode>()
                .SelectMany(node => node is FileGroupNode { IsExpanded: true } group ? group.Children
                                  : node is FileLeafNode leaf ? [leaf]
                                  : Enumerable.Empty<FileLeafNode>())
                .ToList();
            var from = shown.IndexOf(selected);
            var to   = shown.IndexOf(clicked);
            if (from < 0) from = to;

            ClearMarks();
            foreach (var title in shown.Skip(Math.Min(from, to)).Take(Math.Abs(from - to) + 1))
                title.IsMarked = true;
            return;
        }

        // The selected file is part of the pick from the start.
        if (selected != null && Titles().All(title => !title.IsMarked)) selected.IsMarked = true;
        clicked.IsMarked = !clicked.IsMarked;
    }

    // Join is offered on a file that is one of several picked, none of them
    // joined or split already, and Split on one such file. A right-click
    // outside the pick ends it, as in Windows.
    private void FileMenu_Opened(object sender, RoutedEventArgs e)
    {
        var menu = (ContextMenu)sender;
        if (menu.DataContext is not FileLeafNode leaf) return;
        if (!leaf.IsMarked) ClearMarks();

        var picked = Titles().Where(title => title.IsMarked).ToList();
        var join   = menu.Items.OfType<MenuItem>().First(item => item.Tag is "Join");
        join.Visibility = _isTranscodeMode ? Visibility.Collapsed : Visibility.Visible;
        join.IsEnabled  = picked.Count > 1 && picked.All(title => !title.HasRows);

        var split = menu.Items.OfType<MenuItem>().First(item => item.Tag is "Split");
        split.Visibility = _isTranscodeMode || leaf.HasRows ? Visibility.Collapsed : Visibility.Visible;
        split.IsEnabled  = picked.Count < 2;
    }

    // Checks the picked files against each other, then saves them as one
    // title. A difference that stops the join, or may spoil it, is shown in a
    // table (JoinCompareDialog).
    private async void Join_Click(object sender, RoutedEventArgs e)
    {
        var folder = _selectedMovieFolder;
        var parts  = JoinedTitles.InOrder(Titles().Where(title => title.IsMarked).Select(title => title.FileName).ToList());

        var title = JoinedTitles.NameFrom(parts[0]);
        if (title == null)
        {
            // No part number to drop, so the name has to come from the user.
            if (ShowRenameDialog(parts[0], "Name of the Joined Title") is not { } typed) return;
            title = typed.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase) ? typed : typed + ".mkv";
        }
        if (NameInUse(title))
        {
            MessageDialog.Show(this, $"These files would be joined as\n\n{title}\n\n" +
                "but a file in this folder already has that name. Rename one of them, then join again.",
                "Join", DialogIcon.Warning);
            return;
        }

        List<JoinRow> rows;
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            var tracks = new List<List<JoinTrack>>();
            foreach (var part in parts)
                tracks.Add(await FfprobeService.ProbeJoinTracksAsync(Path.Combine(_inputDirectory, folder, part)));
            rows = JoinCheck.Compare(tracks);
        }
        catch (Exception ex)
        {
            // FfprobeService reports a failed probe as a plain Exception.
            Mouse.OverrideCursor = null;
            MessageDialog.Show(this, $"Could not read the files' tracks:\n{ex.Message}", "Join", DialogIcon.Error);
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }

        if (folder != _selectedMovieFolder) return;   // another folder was opened meanwhile
        if (rows.Any(row => row.Verdict != JoinVerdict.Same) && !JoinCompareDialog.Show(this, parts, rows)) return;

        try
        {
            JoinedTitles.Save(_inputDirectory, folder, title, parts.Select(part => new JoinPart(part)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageDialog.Show(this, $"Could not save the join:\n{ex.Message}", "Join", DialogIcon.Error);
            return;
        }
        RelistFiles(title);
    }

    // Cuts a part's start or end off at a cut point, for the play window's Cut
    // everything before and Cut everything after. Returns what the window shows.
    private static string SetCut(string inputDirectory, string folder, FilePartNode part, bool isStart, double at)
    {
        try
        {
            double? start = isStart ? at : part.Start;
            double? end   = isStart ? part.End : at;
            if (start <= 0.1) start = null;   // the file's own first picture
            if ((start ?? 0) >= end) return "The end has to come after the start.";

            if (!JoinedTitles.SetCuts(inputDirectory, folder, part.Title.FileName, part.FileName, start, end))
                return "These files aren't joined any more.";
            part.SetCuts(start, end);
            return isStart ? $"Starts at {JoinCuts.Label(at)}" : $"Ends at {JoinCuts.Label(at)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return $"The cut could not be saved: {ex.Message}";
        }
    }

    private void ClearCuts_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not FilePartNode part) return;
        try
        {
            JoinedTitles.SetCuts(_inputDirectory, _selectedMovieFolder, part.Title.FileName, part.FileName, null, null);
            part.SetCuts(null, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageDialog.Show(this, $"Could not clear the cuts:\n{ex.Message}", "Clear Cuts", DialogIcon.Error);
        }
    }

    // Plays about ten seconds from each side of where the parts meet, joined
    // and cut as the run would (JoinCuts).
    private async void PreviewJoin_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not FileLeafNode { IsJoined: true } leaf) return;
        if (!ToolPaths.Ready(this, "Preview Join", Tool.MkvMerge, Tool.FFprobe, Tool.FFmpeg)) return;

        var files = JoinInputs(leaf);
        Mouse.OverrideCursor = Cursors.Wait;
        string preview;
        try
        {
            // A preview still playing holds the file this one replaces.
            await PlayWindow.CloseOpenAsync();
            preview = await JoinCuts.MakePreviewAsync(leaf.FileName, files);
        }
        catch (Exception ex)
        {
            // FfprobeService reports a failed probe as a plain Exception.
            Mouse.OverrideCursor = null;
            MessageDialog.Show(this, $"Could not make the preview:\n{ex.Message}", "Preview Join", DialogIcon.Error);
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
        PlayWindow.Play(this, preview, isPreview: true);
    }

    // A joined title's files with their cuts.
    private List<JoinInput> JoinInputs(FileLeafNode leaf) =>
        leaf.Parts.Select(part => new JoinInput(
            Path.Combine(_inputDirectory, _selectedMovieFolder, part.FileName), part.Start, part.End)).ToList();

    // Undoes a join. The title's track settings go with it; its files, and
    // any settings they had of their own, are as they were before.
    private void Separate_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not FileLeafNode { IsJoined: true } leaf) return;

        if ((leaf.HasSettings || leaf.Parts.Any(part => part.HasCuts)) && !ConfirmDialog.Show(this,
                $"Separate {leaf.DisplayName}?\n\nIts cuts and saved track settings will be deleted too. The files themselves aren't touched.",
                "Separate", "Separate", cancelIsDefault: true))
            return;

        try
        {
            JoinedTitles.Delete(_inputDirectory, _selectedMovieFolder, leaf.FileName);
            File.Delete(FileSettings.PathFor(_inputDirectory, transcode: false, _selectedMovieFolder, leaf.FileName));
        }
        catch (DirectoryNotFoundException)
        {
            // The records are gone already.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageDialog.Show(this, $"Could not separate the title:\n{ex.Message}", "Separate", DialogIcon.Error);
        }
        RelistFiles(leaf.SourceFiles[0]);
    }

    // Lists the folder's files again and selects one.
    private void RelistFiles(string fileToSelect)
    {
        ClearTrackTables();
        HideSelectedFileBar();
        ListFiles(_selectedMovieFolder, FolderList.SelectedItem is SeasonNode);

        if (FindLeafByFileName(fileToSelect) is not { } leaf) return;
        if (FileTree.Items.OfType<FileGroupNode>().FirstOrDefault(g => g.Children.Contains(leaf)) is { } group)
            group.IsExpanded = true;
        leaf.IsSelected = true;
    }

    // Whether a file or a joined title in the selected folder has the name.
    private bool NameInUse(string fileName) =>
        File.Exists(Path.Combine(_inputDirectory, _selectedMovieFolder, fileName)) ||
        Titles().Any(title => title.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase));

    // A joined title's name is only in its records; its files keep theirs.
    private void RenameJoined(FileLeafNode leaf, string newFileName)
    {
        if (!newFileName.Equals(leaf.FileName, StringComparison.OrdinalIgnoreCase) && NameInUse(newFileName))
        {
            MessageDialog.Show(this, $"A file named \"{newFileName}\" already exists in this folder.",
                "Rename Failed", DialogIcon.Warning);
            return;
        }

        try
        {
            JoinedTitles.Rename(_inputDirectory, _selectedMovieFolder, leaf.FileName, newFileName);
            var settings = FileSettings.PathFor(_inputDirectory, transcode: false, _selectedMovieFolder, leaf.FileName);
            if (File.Exists(settings))
                File.Move(settings, FileSettings.PathFor(_inputDirectory, transcode: false, _selectedMovieFolder, newFileName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageDialog.Show(this, $"Could not rename the title:\n{ex.Message}", "Rename Failed", DialogIcon.Error);
            return;
        }
        ShowNewName(leaf, newFileName);
    }

    // ── Right-click rename — folder node (left panel) ────────────────
    // Renames the folder on disk and updates the tree node display name.
    // Also renames the matching Remux and Transcode settings subfolders
    // if they exist, so saved settings survive the rename.
    private void RenameFolderNode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem) return;

        FolderNode? folderNode = null;
        if (menuItem.DataContext is FolderNode fn)
            folderNode = fn;
        else if (menuItem.Parent is ContextMenu cm &&
                 cm.PlacementTarget is FrameworkElement fe &&
                 fe.DataContext is FolderNode placementFn)
            folderNode = placementFn;

        if (folderNode == null) return;
        if (string.IsNullOrWhiteSpace(_inputDirectory)) return;

        var oldName = folderNode.FolderPath;   // relative: just the folder name for movies
        var newNameInput = ShowRenameDialog(oldName);
        if (newNameInput == null) return;

        var newName = newNameInput.Trim();
        if (string.IsNullOrWhiteSpace(newName)) return;
        if (newName.Equals(oldName, StringComparison.Ordinal)) return;

        var oldFolderPath = Path.Combine(_inputDirectory, oldName);
        var newFolderPath = Path.Combine(_inputDirectory, newName);

        if (!Directory.Exists(oldFolderPath))
        {
            MessageBox.Show("The original folder could not be found on disk.",
                "Rename Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var isCaseOnly = newName.Equals(oldName, StringComparison.OrdinalIgnoreCase);
        if (!isCaseOnly && Directory.Exists(newFolderPath))
        {
            MessageBox.Show($"A folder named \"{newName}\" already exists.",
                "Rename Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // ── Rename the media folder ───────────────────────────────────
        try
        {
            if (isCaseOnly)
            {
                var tempPath = oldFolderPath + "_tmp_rename_";
                Directory.Move(oldFolderPath, tempPath);
                Directory.Move(tempPath, newFolderPath);
            }
            else
            {
                Directory.Move(oldFolderPath, newFolderPath);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not rename folder:\n{ex.Message}",
                "Rename Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // ── Rename matching settings subfolders ───────────────────────
        foreach (var modeFolder in new[] { "Remux", "Transcode" })
        {
            var oldSettingsPath = Path.Combine(_inputDirectory, modeFolder, oldName);
            var newSettingsPath = Path.Combine(_inputDirectory, modeFolder, newName);

            if (!Directory.Exists(oldSettingsPath)) continue;

            try
            {
                if (isCaseOnly)
                {
                    var tempPath = oldSettingsPath + "_tmp_rename_";
                    Directory.Move(oldSettingsPath, tempPath);
                    Directory.Move(tempPath, newSettingsPath);
                }
                else
                {
                    Directory.Move(oldSettingsPath, newSettingsPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Folder renamed but could not rename {modeFolder} settings folder:\n{ex.Message}",
                    "Settings Rename Warning",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ── Update the tree node ──────────────────────────────────────
        folderNode.FolderPath   = newName;
        folderNode.DisplayName  = newName;

        // If this folder is currently selected, update _selectedMovieFolder
        // so subsequent Save/Load operations use the new path.
        if (_selectedMovieFolder == oldName)
            _selectedMovieFolder = newName;
    }

    // ── Right-click Fix Resolution Label (file leaf context menu) ────
    // Only visible when HasResolutionMismatch is true. Re-probes the file
    // with ffprobe, renames it with the correct resolution label, and
    // clears the orange warning flag.
    private async void FixResolutionLabel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem) return;

        FileLeafNode? leaf = null;
        if (menuItem.DataContext is FileLeafNode fn)
            leaf = fn;
        else if (menuItem.Parent is ContextMenu cm &&
                 cm.PlacementTarget is FrameworkElement fe &&
                 fe.DataContext is FileLeafNode placementFn)
            leaf = placementFn;

        if (leaf == null) return;
        if (string.IsNullOrWhiteSpace(_inputDirectory) ||
            string.IsNullOrWhiteSpace(_selectedMovieFolder)) return;

        var folderPath = Path.Combine(_inputDirectory, _selectedMovieFolder);
        var filePath   = Path.Combine(folderPath, leaf.FileName);

        if (!File.Exists(filePath))
        {
            MessageBox.Show("File not found.", "Fix Resolution",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var probe = await FfprobeService.ProbeFileAsync(filePath);
            var video = probe.RemuxVideo.FirstOrDefault();
            if (video == null) return;

            var label = ResolutionLabel.For(video.Resolution);
            if (string.IsNullOrEmpty(label)) return;

            var nameNoExt    = Path.GetFileNameWithoutExtension(leaf.FileName);
            var bare         = ResolutionSuffix.Replace(nameNoExt, "");
            var newNameNoExt = bare + "-" + label;
            var newFileName  = newNameNoExt + ".mkv";
            var newFilePath  = Path.Combine(folderPath, newFileName);

            if (File.Exists(newFilePath) && !newFilePath.Equals(filePath,
                    StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show($"A file named {newFileName} already exists.",
                    "Fix Resolution", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            File.Move(filePath, newFilePath);
            RenameSettingsFiles(_inputDirectory, _selectedMovieFolder,
                leaf.FileName, newFileName);

            // Update the leaf to reflect the new filename and clear the flag.
            leaf.FileName             = newFileName;
            leaf.DisplayName          = newNameNoExt;
            leaf.HasResolutionMismatch = false;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not fix resolution label:\n{ex.Message}",
                "Fix Resolution Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ── Right-click Delete Settings File (file leaf context menu) ────
    // Deletes the settings record for the current mode (Remux or Transcode).
    // Prompts for confirmation first. Clears the green leaf background and
    // disables View Command after a successful delete.
    private void DeleteSettingsFile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem) return;

        FileLeafNode? leaf = null;
        if (menuItem.DataContext is FileLeafNode fn)
            leaf = fn;
        else if (menuItem.Parent is ContextMenu cm &&
                 cm.PlacementTarget is FrameworkElement fe &&
                 fe.DataContext is FileLeafNode placementFn)
            leaf = placementFn;

        if (leaf == null) return;
        if (string.IsNullOrWhiteSpace(_inputDirectory) ||
            string.IsNullOrWhiteSpace(_selectedMovieFolder)) return;

        var nameNoExt    = Path.GetFileNameWithoutExtension(leaf.FileName);
        var settingsPath = FileSettings.PathFor(_inputDirectory, _isTranscodeMode,
                                                _selectedMovieFolder, leaf.FileName);

        if (!File.Exists(settingsPath))
        {
            MessageBox.Show("No settings file exists for this file.",
                "Delete Settings", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            $"Delete settings file for:\n{nameNoExt}?",
            "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            File.Delete(settingsPath);
            // Clear the green (or red) highlight — no settings any more.
            leaf.HasSettings = false;
            MarkSettingsProblem(leaf, null);
            // Disable View Command — no settings file to view.
            if (!_isTranscodeMode)
                ViewRemuxCommandBtn.IsEnabled = false;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not delete settings file:\n{ex.Message}",
                "Delete Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ── Right-click Open Settings Folder (file leaf context menu) ────
    // Opens the Remux or Transcode settings subfolder for the selected folder
    // in Windows Explorer. Creates the folder if it doesn't exist yet so
    // Explorer always has somewhere to navigate to.
    private void OpenSettingsFolder_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_inputDirectory) ||
            string.IsNullOrWhiteSpace(_selectedMovieFolder)) return;

        var modeFolder   = _isTranscodeMode ? "Transcode" : "Remux";
        var settingsPath = Path.Combine(_inputDirectory, modeFolder, _selectedMovieFolder);

        if (!Directory.Exists(settingsPath))
            Directory.CreateDirectory(settingsPath);

        System.Diagnostics.Process.Start("explorer.exe", settingsPath);
    }

    // Shows a simple rename dialog pre-populated with the current filename
    // (without extension). Returns the new name entered by the user, or null
    // if they cancelled. Does not validate or modify the name.
    private string? ShowRenameDialog(string currentFileName, string title = "Rename File")
    {
        var win = new Window
        {
            Title                 = title,
            Width                 = 500,
            Height                = 140,
            MinWidth              = 350,
            MinHeight             = 140,
            MaxHeight             = 140,
            Owner                 = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background            = (System.Windows.Media.Brush)FindResource("WindowBg"),
            ResizeMode            = ResizeMode.NoResize,
            ShowInTaskbar         = false
        };

        var grid = new Grid { Margin = new Thickness(12) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var textBox = new TextBox
        {
            Text              = currentFileName,
            FontSize          = 13,
            Foreground        = (System.Windows.Media.Brush)FindResource("ForegroundColor"),
            Background        = (System.Windows.Media.Brush)FindResource("InputBg"),
            BorderBrush       = (System.Windows.Media.Brush)FindResource("BorderColor"),
            BorderThickness   = new Thickness(1),
            Padding           = new Thickness(6, 4, 6, 4),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        Grid.SetRow(textBox, 0);

        var buttonPanel = new StackPanel
        {
            Orientation         = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var cancelBtn = new Button
        {
            Content = "Cancel",
            Width   = 80,
            Margin  = new Thickness(0, 0, 8, 0),
            Style   = (Style)FindResource("FlatButton")
        };

        var okBtn = new Button
        {
            Content = "OK",
            Width   = 80,
            Style   = (Style)FindResource("AccentButton"),
            IsDefault = true
        };

        buttonPanel.Children.Add(cancelBtn);
        buttonPanel.Children.Add(okBtn);
        ThemedDialog.UseArrowKeys(win, startOnButtons: false, cancelBtn, okBtn);
        Grid.SetRow(buttonPanel, 2);

        grid.Children.Add(textBox);
        grid.Children.Add(buttonPanel);
        win.Content = grid;

        string? result = null;

        okBtn.Click += (_, _) =>
        {
            var input = textBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(input))
            {
                MessageBox.Show("Please enter a filename.", "Rename",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            result = input;
            win.DialogResult = true;
            win.Close();
        };

        cancelBtn.Click += (_, _) =>
        {
            win.DialogResult = false;
            win.Close();
        };

        // Focus the text box and position caret at the end on load
        win.Loaded += (_, _) =>
        {
            textBox.Focus();
            textBox.CaretIndex = textBox.Text.Length;
        };

        win.ShowDialog();
        return result;
    }

    // ── ShowEditTitleDialog ──────────────────────────────────────────
    // Modal dialog for editing a subtitle track title. Same shape as
    // ShowRenameDialog but with different validation:
    //   - Empty input is allowed — returns "" to clear the title
    //   - Only whitespace is treated as empty and trimmed
    //   - No duplicate-name or filesystem checks (this is metadata,
    //     not a file path)
    // Returns null on cancel, the entered string (possibly empty) on OK.
    // The text is pre-selected on open so a fresh title replaces the old.
    private string? ShowEditTitleDialog(string currentTitle)
    {
        var win = new Window
        {
            Title                 = "Edit Subtitle Title",
            Width                 = 500,
            Height                = 140,
            MinWidth              = 350,
            MinHeight             = 140,
            MaxHeight             = 140,
            Owner                 = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background            = (System.Windows.Media.Brush)FindResource("WindowBg"),
            ResizeMode            = ResizeMode.NoResize,
            ShowInTaskbar         = false
        };

        var grid = new Grid { Margin = new Thickness(12) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var textBox = new TextBox
        {
            Text                     = currentTitle,
            FontSize                 = 13,
            Foreground               = (System.Windows.Media.Brush)FindResource("ForegroundColor"),
            Background               = (System.Windows.Media.Brush)FindResource("InputBg"),
            BorderBrush              = (System.Windows.Media.Brush)FindResource("BorderColor"),
            BorderThickness          = new Thickness(1),
            Padding                  = new Thickness(6, 4, 6, 4),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        Grid.SetRow(textBox, 0);

        var buttonPanel = new StackPanel
        {
            Orientation         = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var cancelBtn = new Button
        {
            Content = "Cancel",
            Width   = 80,
            Margin  = new Thickness(0, 0, 8, 0),
            Style   = (Style)FindResource("FlatButton")
        };

        var okBtn = new Button
        {
            Content   = "OK",
            Width     = 80,
            Style     = (Style)FindResource("AccentButton"),
            IsDefault = true
        };

        buttonPanel.Children.Add(cancelBtn);
        buttonPanel.Children.Add(okBtn);
        ThemedDialog.UseArrowKeys(win, startOnButtons: false, cancelBtn, okBtn);
        Grid.SetRow(buttonPanel, 2);

        grid.Children.Add(textBox);
        grid.Children.Add(buttonPanel);
        win.Content = grid;

        string? result = null;

        okBtn.Click += (_, _) =>
        {
            result = textBox.Text.Trim();   // empty allowed — clears the title
            win.DialogResult = true;
            win.Close();
        };

        cancelBtn.Click += (_, _) =>
        {
            win.DialogResult = false;
            win.Close();
        };

        // Focus and select-all on open so typing overwrites the current value.
        win.Loaded += (_, _) =>
        {
            textBox.Focus();
            textBox.SelectAll();
        };

        win.ShowDialog();
        return result;
    }

    // Saves the file's choices as its settings record (FileSettings). No
    // command and no paths are saved: the command is built each time the
    // file runs, so an Output Directory isn't needed to save.
    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedTitle is not { } leaf)
        {
            MessageBox.Show("No file selected. Please select a file from the tree.",
                "Save Cancelled", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (ChoicesProblem() is { } problem)
        {
            MessageBox.Show(problem, "Save Cancelled", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Mirrors the input folder structure under a "Remux" or "Transcode"
        // subfolder in the input directory, named after the file
        // (category suffix included for extras).
        // e.g. H:\Video\Remux\Casino Royale (2006)\Casino Royale (2006).json
        var modeFolder   = FileSettings.ModeFolder(_isTranscodeMode);
        var settingsFile = FileSettings.PathFor(_inputDirectory, _isTranscodeMode,
                                                _selectedMovieFolder, leaf.FileName);

        if (File.Exists(settingsFile))
        {
            var result = MessageBox.Show(
                $"{modeFolder} settings already exist. Overwrite?",
                $"{modeFolder} Settings",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;
        }

        try
        {
            if (_isTranscodeMode)
                FileSettings.Write(settingsFile, FileSettings.FromTranscode(
                    TranscodeVideoTracks.FirstOrDefault(), TranscodeAudioTracks, TranscodeSubtitleTracks));
            else
                FileSettings.Write(settingsFile, FileSettings.FromRemux(RemuxAudioTracks, RemuxSubtitleTracks));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Could not save settings file:\n{ex.Message}",
                "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // Saved settings are current, so any problem the old ones had is gone.
        leaf.HasSettings = true;
        MarkSettingsProblem(leaf, null);
        if (_isTranscodeMode)
        {
            if (TranscodeVideoTracks.FirstOrDefault() is { } video)
                video.QualityFlagsMismatch = false;
            RefreshVideoWarningColumn();
        }
        else
        {
            ViewRemuxCommandBtn.IsEnabled = true;
        }
    }

    // Why the on-screen choices can't be saved or run, or null.
    private string? ChoicesProblem()
    {
        if (!_isTranscodeMode)
            return RemuxAudioTracks.Any(t => t.IsSelected)
                ? null
                : "No audio tracks selected. Please select at least one audio track.";

        if (TranscodeAudioTracks.Count == 0)
            return "No audio tracks found. The source file may be invalid.";
        return TranscodeAudioTracks.Any(t => t.IsSelected)
            ? null
            : "No audio tracks are selected. Please select at least one audio track.";
    }

    // ── View Command ──────────────────────────────────────────────────
    // Shows the command built from the on-screen choices, as saving them
    // and running would give (the Output Directory box stands in for the
    // run's Output). When the file has saved settings and the on-screen
    // choices differ from them, an amber warning says so.
    private async void ViewCommand_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedTitle is not { } leaf) return;

        if (string.IsNullOrWhiteSpace(OutputDirectoryBox.Text))
        {
            MessageBox.Show("No output directory chosen.",
                "View Command", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var inputFiles = leaf.SourceFiles
            .Select(name => Path.Combine(_inputDirectory, _selectedMovieFolder, name)).ToList();
        var outputFile = Path.Combine(OutputDirectoryBox.Text, _selectedMovieFolder, leaf.FileName);

        string command;
        try
        {
            command = _isTranscodeMode
                ? CommandBuilder.BuildTranscodeCommand(
                    outputFile, inputFiles[0], TranscodeVideoTracks, TranscodeAudioTracks, TranscodeSubtitleTracks)
                : CommandBuilder.BuildRemuxCommand(
                    outputFile, inputFiles, RemuxAudioTracks, RemuxSubtitleTracks,
                    leaf.IsSplit
                        ? await SplitTitles.SplitOptionAsync(inputFiles[0], leaf.NewFiles.Select(row => row.ToPart()).ToList())
                        : await JoinCuts.SplitOptionAsync(JoinInputs(leaf)));
        }
        catch (Exception ex)
        {
            // CommandBuilder's own checks, or a failed probe of the cuts
            // (FfprobeService reports that as a plain Exception).
            MessageBox.Show(ex.Message, "View Command",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ShowCommandPreview(command, leaf.FileName, ChoicesDifferFromSaved(leaf));
    }

    // True when the file has saved settings and the on-screen choices
    // differ from them. The GPU vendor and quality flags are left out: they
    // aren't chosen on screen (the Warning column reports flags that differ
    // from Preferences). A record that can't be read counts as differing.
    private bool ChoicesDifferFromSaved(FileLeafNode leaf)
    {
        var path = FileSettings.PathFor(_inputDirectory, _isTranscodeMode, _selectedMovieFolder, leaf.FileName);
        try
        {
            if (_isTranscodeMode)
            {
                if (FileSettings.Read<TranscodeSettings>(path) is not { } saved) return false;
                var current = FileSettings.FromTranscode(
                    TranscodeVideoTracks.FirstOrDefault(), TranscodeAudioTracks, TranscodeSubtitleTracks);
                current.GpuVendor    = saved.GpuVendor;
                current.QualityFlags = saved.QualityFlags;
                return !FileSettings.SameChoices(current, saved);
            }

            return FileSettings.Read<RemuxSettings>(path) is { } savedRemux &&
                   !FileSettings.SameChoices(FileSettings.FromRemux(RemuxAudioTracks, RemuxSubtitleTracks), savedRemux);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return true;
        }
    }

    // Opens a small owned window showing the full command string in a
    // selectable, word-wrapped TextBox with a Copy button.
    // showStaleWarning: true when the displayed command was read from a settings
    // file that differs from the current UI state — prompts the user to re-save.
    private void ShowCommandPreview(string command, string fileName, bool showStaleWarning = false)
    {
        // ── Window shell ──────────────────────────────────────────────
        var win = new Window
        {
            Title           = $"Command — {fileName}",
            Width           = 800,
            Height          = showStaleWarning ? 340 : 300,
            MinWidth        = 400,
            MinHeight       = 160,
            Owner           = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background      = (System.Windows.Media.Brush)
                                  FindResource("WindowBg"),
            ResizeMode      = ResizeMode.CanResizeWithGrip,
            ShowInTaskbar   = false
        };

        // ── Layout ────────────────────────────────────────────────────
        var grid = new Grid { Margin = new Thickness(12) };

        var rowIdx = 0;

        // Warning row (only added when needed)
        if (showStaleWarning)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });

            var warning = new TextBlock
            {
                Text         = "⚠ The current selections differ from the saved settings file. " +
                               "This command shows the current selections. " +
                               "Save the settings to update them.",
                TextWrapping = TextWrapping.Wrap,
                Foreground   = new System.Windows.Media.SolidColorBrush(
                                   System.Windows.Media.Color.FromRgb(0xFF, 0xC1, 0x07)),
                FontSize     = 12,
                Padding      = new Thickness(4, 2, 4, 2)
            };
            Grid.SetRow(warning, rowIdx++);
            grid.Children.Add(warning);
            rowIdx++; // skip spacer row
        }

        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // ── Command TextBox ───────────────────────────────────────────
        var textBox = new TextBox
        {
            Text              = command,
            IsReadOnly        = true,
            TextWrapping      = TextWrapping.Wrap,
            VerticalScrollBarVisibility   = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            FontFamily        = new System.Windows.Media.FontFamily("Consolas"),
            FontSize          = 12,
            Foreground        = (System.Windows.Media.Brush)FindResource("ForegroundColor"),
            Background        = (System.Windows.Media.Brush)FindResource("SurfaceBg"),
            BorderBrush       = (System.Windows.Media.Brush)FindResource("BorderColor"),
            BorderThickness   = new Thickness(1),
            Padding           = new Thickness(8),
            IsReadOnlyCaretVisible = true
        };
        Grid.SetRow(textBox, rowIdx++);
        rowIdx++; // skip spacer row

        // ── Copy button ───────────────────────────────────────────────
        var copyBtn = new Button
        {
            Content             = "Copy to Clipboard",
            HorizontalAlignment = HorizontalAlignment.Right,
            Style               = (Style)FindResource("AccentButton")
        };
        copyBtn.Click += (_, _) =>
        {
            Clipboard.SetText(command);
            copyBtn.Content = "Copied!";
        };
        Grid.SetRow(copyBtn, rowIdx);

        grid.Children.Add(textBox);
        grid.Children.Add(copyBtn);
        win.Content = grid;

        // Select all text immediately so the user can Ctrl+C without clicking
        win.Loaded += (_, _) => textBox.SelectAll();

        win.ShowDialog();
    }

    // Returns the full path to the currently selected file in the TreeView,
    // or null if nothing is selected.
    private string? GetSelectedFilePath()
    {
        // A joined title doesn't exist as a file until it runs, so it gives its
        // first part; a part gives itself.
        var fileName = FileTree.SelectedItem is FilePartNode part ? part.FileName : SelectedTitle?.SourceFiles[0];
        if (fileName == null || string.IsNullOrEmpty(_inputDirectory) || string.IsNullOrEmpty(_selectedMovieFolder))
            return null;
        return Path.Combine(_inputDirectory, _selectedMovieFolder, fileName);
    }

    // ── Preferences ──────────────────────────────────────────────────
    // Internal: ToolPaths opens it when a mode's tools are missing.
    internal void OpenPreferences()
    {
        var prefs = new UserPreferences { Owner = this };
        prefs.ShowDialog();

        UpdateSubtitleEditButton();

        // A raised Discs ripped at once starts discs queued behind the old limit.
        RipContent.StartQueuedRips();
    }

    // Subtitle Edit is optional: without it its button is greyed, with a
    // tooltip saying why.
    private void UpdateSubtitleEditButton()
    {
        var path = AppSettings.Instance.SubtitleEdit_Path;
        OpenInSubtitleEditBtn.IsEnabled = ToolPaths.Found(path);
        OpenInSubtitleEditBtn.ToolTip   = OpenInSubtitleEditBtn.IsEnabled ? null
            : string.IsNullOrWhiteSpace(path) ? "Subtitle Edit isn't set up. Set its path in Preferences → Tool Paths."
            : $"Subtitle Edit was not found at {path}. Check its path in Preferences → Tool Paths.";
    }

    // ── Menu handlers ────────────────────────────────────────────────
    // ── History menu ─────────────────────────────────────────────────

    private void ClearInputHistory_Click(object sender, RoutedEventArgs e)
    {
        if (_mode == UserMode.Rip)
        {
            RipContent.ClearBackupHistory();
            return;
        }

        var result = MessageBox.Show(
            "Clear the input directory history?",
            "Clear Input History",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        AppSettings.Instance.RecentInputFolders.Clear();
        AppSettings.Instance.Save();
        RefreshHistoryDropdowns();
    }

    // In Rip mode this clears Rip's Output history, which is the list
    // Remux's Input uses (RipView.ClearOutputHistory).
    private void ClearOutputHistory_Click(object sender, RoutedEventArgs e)
    {
        if (_mode == UserMode.Rip)
        {
            RipContent.ClearOutputHistory();
            return;
        }

        var result = MessageBox.Show(
            "Clear the output directory history?",
            "Clear Output History",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        AppSettings.Instance.RecentOutputFolders.Clear();
        AppSettings.Instance.Save();
        RefreshHistoryDropdowns();
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    // The lookup sources' credits are required by their terms (AboutDialog).
    private void About_Click(object sender, RoutedEventArgs e) => AboutDialog.Show(this);

    private void Preferences_Click(object sender, RoutedEventArgs e) => OpenPreferences();

    // Window menu (Rip mode): one Show Output item per disc with output,
    // listed afresh each time the menu opens (group M).
    private void WindowMenu_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, WindowMenu)) return;
        WindowMenu.Items.Clear();
        var sources = RipContent.OutputSources();
        if (sources.Count == 0)
        {
            WindowMenu.Items.Add(new MenuItem { Header = "No output yet", IsEnabled = false });
            return;
        }
        foreach (var output in sources)
        {
            var item = new MenuItem { Header = $"Output - {output.Name}" };
            item.Click += (_, _) => RipContent.ShowOutput(output);
            WindowMenu.Items.Add(item);
        }
    }

    // Help -> User Guide: the wiki on GitHub, in the browser (Andy, 2026-12-04).
    private void UserGuide_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(WebLink.UserGuide) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            MessageBox.Show(this, $"The user guide could not be opened:\n{ex.Message}\n\n{WebLink.UserGuide}",
                "User Guide", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Run_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_inputDirectory))
        {
            MessageBox.Show("Please select an input directory first.",
                "No Input Directory", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(OutputDirectoryBox.Text))
        {
            MessageBox.Show("Please select an output directory first.",
                "No Output Directory", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!ToolPaths.Ready(this, _mode)) return;

        var runWindow = new RunRemux(_inputDirectory, OutputDirectoryBox.Text, _isTranscodeMode);
        runWindow.Owner = this;

        // When the Run window closes, refresh the main folder tree so any
        // folders that were moved to Completed\ are no longer shown.
        runWindow.RunCompleted += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_inputDirectory))
                LoadMovieFolders(_inputDirectory);
        };

        runWindow.ShowDialog();
    }

    // ── Transcode Audio: derived sub-row management ───────────────────

    // Called when the user clicks + on a lossless parent audio row.
    // Inserts a new derived lossy sub-row immediately after the parent.
    // The sub-row inherits the parent's stream index as its source and
    // defaults to eac3 at 640 kbps — both changeable by the user.
    // Multiple sub-rows can be added to the same parent (e.g. 5.1 + stereo).
    private void AddDerivedRow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not TranscodeAudioTrack parent)
            return;

        // Defaults to eac3 at the Preferences sub-row bitrate; both changeable.
        var subRow = FileSettings.NewSubRow(parent, "eac3", "Keep", AppSettings.Instance.SubRowDefaultBitRate);
        FileSettings.InsertSubRow(TranscodeAudioTracks, parent, subRow);
    }

    // Called when the user clicks — on a sub-row.
    // Removes that sub-row from the collection.
    private void RemoveDerivedRow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not TranscodeAudioTrack subRow)
            return;

        TranscodeAudioTracks.Remove(subRow);
    }

    // ── Helpers ──────────────────────────────────────────────────────
    internal static void TryLaunch(string exe, string arg)
    {
        try
        {
            System.Diagnostics.Process.Start(exe, $"\"{arg}\"");
        }
        catch
        {
            MessageBox.Show($"Could not launch {exe}.\nCheck the path in Preferences.",
                "Launch Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

// ── InverseBoolConverter ──────────────────────────────────────────────
// Converts bool → bool by negating it.
// Used to disable dropdowns when HasDoVi is true:
//   IsEnabled="{Binding HasDoVi, Converter={StaticResource InverseBoolConverter}}"
// When HasDoVi=true → IsEnabled=false (locked).
// When HasDoVi=false → IsEnabled=true (normal).
public class InverseBoolConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter,
        System.Globalization.CultureInfo culture)
        => value is bool b && !b;

    public object ConvertBack(object value, Type targetType, object parameter,
        System.Globalization.CultureInfo culture)
        => value is bool b && !b;
}

// ── PresetMismatchBrushConverter ──────────────────────────────────────
// Converts PresetMismatch bool → Brush for the Preset ComboBox Background.
// When true → amber (#FFF3CD) fill to indicate the saved preset differs
// from the current app default. When false → transparent (theme default).
public class PresetMismatchBrushConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter,
        System.Globalization.CultureInfo culture)
        => value is bool b && b
            ? new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xFF, 0xC1, 0x07))
            : System.Windows.Media.Brushes.Transparent;

    public object ConvertBack(object value, Type targetType, object parameter,
        System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}
