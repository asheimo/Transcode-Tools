// ============================================================
// UserPreferences.xaml.cs
// ------------------------------------------------------------
// Code-behind for the User Preferences window.
// Handles loading settings into the form, saving them back,
// and the Where/Browse button logic for each tool path.
//
// Encode tab notes:
//   CbxGpuVendor selection shows/hides PnlNvidia or PnlIntel.
//   Each panel has its own preset ComboBox:
//     CbxDefaultPreset    — NVIDIA (p1–p7 / None)
//     CbxQsvDefaultPreset — Intel  (veryfast–veryslow)
//   Only the active panel's combo is read/written at save time.
//   AppSettings.DefaultPreset stores a single string; we just
//   save whichever vendor is currently selected.
// ============================================================

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TranscodeTools;

public partial class UserPreferences : Window
{
    // ── Snapshot for Cancel ──────────────────────────────────────────
    // Immutable copy of all settings captured when the window opens.
    // Cancel restores from this rather than from disk, so in-memory
    // state is always consistent with what the user actually saved.
    private record SettingsSnapshot(
        string MPV_Path,
        string SubtitleEdit_Path,
        string FFmpeg_Path,
        string FFprobe_Path,
        string MKVPropEdit_Path,
        string MKVMerge_Path,
        string MakeMKV_Path,
        List<string> RipHiddenExtraTypes,
        List<LookupSourceSetting> LookupSources,
        List<MultiSeasonShow> MultiSeasonShows,
        int    RipDiscsAtOnce,
        string MKVMerge_Defaults,
        string MKVMerge_Options,
        string RoboCopy_Defaults,
        bool   AlwaysConvertToHevc,
        string GpuVendor,
        string DefaultPreset,
        string NvencQualityFlags,
        string QsvQualityFlags,
        string SubRowDefaultBitRate,
        int    RecentFolderHistorySize,
        string TitleCaseAcronyms,
        bool   TitleCaseEnabled,
        bool   ResolutionAppendEnabled,
        bool   ResolutionVerifyAlways,
        bool   AutoCorrectResolutionMismatch,
        bool   WriteLogFiles,
        bool   MkvMergeVerbose,
        bool   FfmpegVerboseLogging,
        string FfmpegLogLevel,
        bool   RipVerboseLogging,
        bool   DisableMoveCompleted
    );

    private readonly SettingsSnapshot _snapshot;

    // ── Constructor ──────────────────────────────────────────────────
    public UserPreferences()
    {
        InitializeComponent();

        // Capture snapshot BEFORE LoadSettings() — snapshot must reflect
        // the on-disk state, not any default the UI might substitute.
        var s = AppSettings.Instance;
        _snapshot = new SettingsSnapshot(
            s.MPV_Path,
            s.SubtitleEdit_Path,
            s.FFmpeg_Path,
            s.FFprobe_Path,
            s.MKVPropEdit_Path,
            s.MKVMerge_Path,
            s.MakeMKV_Path,
            s.RipHiddenExtraTypes.ToList(),
            s.LookupSources.Select(x => x.Copy()).ToList(),
            s.MultiSeasonShows.Select(x => x.Copy()).ToList(),
            s.RipDiscsAtOnce,
            s.MKVMerge_Defaults,
            s.MKVMerge_Options,
            s.RoboCopy_Defaults,
            s.AlwaysConvertToHevc,
            s.GpuVendor,
            s.DefaultPreset,
            s.NvencQualityFlags,
            s.QsvQualityFlags,
            s.SubRowDefaultBitRate,
            s.RecentFolderHistorySize,
            string.Join(",", s.TitleCaseAcronyms),
            s.TitleCaseEnabled,
            s.ResolutionAppendEnabled,
            s.ResolutionVerifyAlways,
            s.AutoCorrectResolutionMismatch,
            s.WriteLogFiles,
            s.MkvMergeVerbose,
            s.FfmpegVerboseLogging,
            s.FfmpegLogLevel,
            s.RipVerboseLogging,
            s.DisableMoveCompleted
        );

        LoadSettings();
    }

    // ── Click-to-select-all ──────────────────────────────────────────
    // Fires on every keyboard-focus change within the window.
    // If a TextBox gained focus, select its entire contents.
    // One handler on the Window covers all text boxes automatically.
    private void Window_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus is TextBox tb)
            tb.SelectAll();
    }

    // ── LoadSettings ─────────────────────────────────────────────────
    // Reads AppSettings.Instance and populates every control.
    private void LoadSettings()
    {
        var s = AppSettings.Instance;

        // Tool Paths tab
        TbxMPV.Text            = s.MPV_Path;
        TbxSubtitleEdit.Text   = s.SubtitleEdit_Path;
        TbxFFmpeg.Text         = s.FFmpeg_Path;
        TbxFFprobe.Text        = s.FFprobe_Path;
        TbxMKVPropEdit.Text    = s.MKVPropEdit_Path;
        TbxMKVMerge.Text       = s.MKVMerge_Path;
        TbxMakeMKV.Text        = s.MakeMKV_Path;

        // Rip tab
        ExtraTypesPanel.Children.Clear();
        foreach (var type in TitleType.Extras)
        {
            ExtraTypesPanel.Children.Add(new CheckBox
            {
                Content             = type.Label,
                Tag                 = type.Suffix,
                IsChecked           = !s.RipHiddenExtraTypes.Contains(type.Suffix, StringComparer.OrdinalIgnoreCase),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin              = new Thickness(0, 0, 0, 4),
            });
        }
        _sources.Clear();
        foreach (var source in s.LookupSources)
            _sources.Add(new SourceRow(source.Copy()));
        SourceList.ItemsSource   = _sources;
        SourceList.SelectedIndex = _sources.Count > 0 ? 0 : -1;
        _multiSeason.Clear();
        foreach (var show in s.MultiSeasonShows)
            _multiSeason.Add(show.Copy());
        MultiSeasonList.ItemsSource = _multiSeason;
        UpdateMultiSeasonEmpty();
        TbxRipDiscsAtOnce.Text = s.RipDiscsAtOnce.ToString();

        // Encode tab — vendor selector (triggers panel swap via SelectionChanged)
        CbxGpuVendor.SelectedItem = s.GpuVendor;
        if (CbxGpuVendor.SelectedItem == null) CbxGpuVendor.SelectedIndex = 0;

        // Load the saved preset into the correct vendor combo.
        // The other combo keeps its XAML default — the user only interacts
        // with one at a time, and SaveSettings only reads the active one.
        var isIntel = s.GpuVendor.Equals("Intel", StringComparison.OrdinalIgnoreCase);
        if (isIntel)
        {
            CbxQsvDefaultPreset.SelectedItem = s.DefaultPreset;
            if (CbxQsvDefaultPreset.SelectedItem == null) CbxQsvDefaultPreset.SelectedIndex = 3; // medium
        }
        else
        {
            CbxDefaultPreset.SelectedItem = s.DefaultPreset;
            if (CbxDefaultPreset.SelectedItem == null) CbxDefaultPreset.SelectedIndex = 5; // p5
        }

        TbxNvencQualityFlags.Text      = s.NvencQualityFlags;
        TbxQsvQualityFlags.Text        = s.QsvQualityFlags;
        CbxSubRowDefaultBitRate.SelectedItem = s.SubRowDefaultBitRate;
        if (CbxSubRowDefaultBitRate.SelectedItem == null) CbxSubRowDefaultBitRate.SelectedIndex = 2; // 640
        ChkAlwaysConvertToHevc.IsChecked = s.AlwaysConvertToHevc;

        // Remux tab
        TbxMKVMergeDefaults.Text = s.MKVMerge_Defaults;
        TbxMKVMergeOptions.Text  = s.MKVMerge_Options;
        TbxRoboCopyDefaults.Text = s.RoboCopy_Defaults;

        // File Names tab
        ChkTitleCase.IsChecked              = s.TitleCaseEnabled;
        TbxAcronyms.Text                    = string.Join(", ", s.TitleCaseAcronyms);
        ChkResolutionAppend.IsChecked              = s.ResolutionAppendEnabled;
        ChkResolutionVerifyAlways.IsChecked        = s.ResolutionVerifyAlways;
        ChkAutoCorrectResolutionMismatch.IsChecked = s.AutoCorrectResolutionMismatch;
        ChkAutoCorrectResolutionMismatch.IsEnabled = s.ResolutionVerifyAlways;

        // Run tab
        ChkWriteLogFiles.IsChecked          = s.WriteLogFiles;
        ChkMkvMergeVerbose.IsChecked        = s.MkvMergeVerbose;
        ChkMkvMergeVerbose.IsEnabled        = s.WriteLogFiles;
        ChkFfmpegVerboseLogging.IsChecked   = s.FfmpegVerboseLogging;
        ChkFfmpegVerboseLogging.IsEnabled   = s.WriteLogFiles;
        CbxFfmpegLogLevel.SelectedItem      = s.FfmpegLogLevel;
        if (CbxFfmpegLogLevel.SelectedItem == null) CbxFfmpegLogLevel.SelectedIndex = 2; // verbose
        CbxFfmpegLogLevel.IsEnabled         = s.WriteLogFiles && s.FfmpegVerboseLogging;
        ChkRipVerboseLogging.IsChecked      = s.RipVerboseLogging;
        ChkRipVerboseLogging.IsEnabled      = s.WriteLogFiles;
        ChkAutoMoveCompleted.IsChecked      = s.DisableMoveCompleted;
        TbxHistorySize.Text                 = s.RecentFolderHistorySize.ToString();
    }

    // ── SaveSettings ─────────────────────────────────────────────────
    // Writes all control values back to AppSettings and persists to disk.
    private void SaveSettings()
    {
        var s = AppSettings.Instance;

        // Tool Paths
        s.MPV_Path          = TbxMPV.Text;
        s.SubtitleEdit_Path = TbxSubtitleEdit.Text;
        s.FFmpeg_Path       = TbxFFmpeg.Text;
        s.FFprobe_Path      = TbxFFprobe.Text;
        s.MKVPropEdit_Path  = TbxMKVPropEdit.Text;
        s.MKVMerge_Path     = TbxMKVMerge.Text;
        s.MakeMKV_Path      = TbxMakeMKV.Text;

        // Rip
        s.RipHiddenExtraTypes = ExtraTypesPanel.Children.OfType<CheckBox>()
            .Where(c => c.IsChecked != true)
            .Select(c => (string)c.Tag)
            .ToList();
        s.LookupSources = _sources.Select(r => r.Setting.Copy()).ToList();
        s.MultiSeasonShows = _multiSeason.Select(x => x.Copy()).ToList();
        if (int.TryParse(TbxRipDiscsAtOnce.Text, out var discsAtOnce) && discsAtOnce > 0)
            s.RipDiscsAtOnce = discsAtOnce;

        // Encode
        s.GpuVendor = CbxGpuVendor.SelectedItem as string ?? "NVIDIA";

        // Read preset from whichever panel is currently active.
        // The inactive panel's combo is ignored — its value may be stale
        // from a previous session with a different vendor.
        var isIntel = s.GpuVendor.Equals("Intel", StringComparison.OrdinalIgnoreCase);
        s.DefaultPreset = isIntel
            ? CbxQsvDefaultPreset.SelectedItem as string ?? "medium"
            : CbxDefaultPreset.SelectedItem    as string ?? "p5";

        s.NvencQualityFlags     = TbxNvencQualityFlags.Text;
        s.QsvQualityFlags       = TbxQsvQualityFlags.Text;
        s.SubRowDefaultBitRate  = CbxSubRowDefaultBitRate.SelectedItem as string ?? "640";
        s.AlwaysConvertToHevc   = ChkAlwaysConvertToHevc.IsChecked == true;

        // Remux
        s.MKVMerge_Defaults = TbxMKVMergeDefaults.Text;
        s.MKVMerge_Options  = TbxMKVMergeOptions.Text;
        s.RoboCopy_Defaults = TbxRoboCopyDefaults.Text;

        // File Names
        s.TitleCaseEnabled        = ChkTitleCase.IsChecked == true;
        s.ResolutionAppendEnabled         = ChkResolutionAppend.IsChecked == true;
        s.ResolutionVerifyAlways          = ChkResolutionVerifyAlways.IsChecked == true;
        s.AutoCorrectResolutionMismatch   = ChkAutoCorrectResolutionMismatch.IsChecked == true;
        s.TitleCaseAcronyms       = TbxAcronyms.Text
            .Split(',')
            .Select(a => a.Trim())
            .Where(a => !string.IsNullOrEmpty(a))
            .ToList();

        // Run
        s.WriteLogFiles        = ChkWriteLogFiles.IsChecked == true;
        s.MkvMergeVerbose      = ChkMkvMergeVerbose.IsChecked == true;
        s.FfmpegVerboseLogging = ChkFfmpegVerboseLogging.IsChecked == true;
        s.RipVerboseLogging    = ChkRipVerboseLogging.IsChecked == true;
        s.FfmpegLogLevel       = CbxFfmpegLogLevel.SelectedItem as string ?? "verbose";
        s.DisableMoveCompleted = ChkAutoMoveCompleted.IsChecked == true;
        if (int.TryParse(TbxHistorySize.Text, out var histSize) && histSize > 0)
            s.RecentFolderHistorySize = histSize;

        s.Save();
    }

    // ── OK / Cancel ──────────────────────────────────────────────────

    private void BtnOK_Click(object sender, RoutedEventArgs e)
    {
        SaveSettings();

        if (!AppSettings.Instance.AllPathsSet())
        {
            MessageBox.Show(
                "Please set all tool paths before continuing.",
                "Application Paths Missing",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        // Restore every setting to the snapshot taken at open time.
        // This discards any edits the user made without saving them.
        var s = AppSettings.Instance;
        s.MPV_Path                = _snapshot.MPV_Path;
        s.SubtitleEdit_Path       = _snapshot.SubtitleEdit_Path;
        s.FFmpeg_Path             = _snapshot.FFmpeg_Path;
        s.FFprobe_Path            = _snapshot.FFprobe_Path;
        s.MKVPropEdit_Path        = _snapshot.MKVPropEdit_Path;
        s.MKVMerge_Path           = _snapshot.MKVMerge_Path;
        s.MakeMKV_Path            = _snapshot.MakeMKV_Path;
        s.RipHiddenExtraTypes     = _snapshot.RipHiddenExtraTypes.ToList();
        s.LookupSources           = _snapshot.LookupSources.Select(x => x.Copy()).ToList();
        s.MultiSeasonShows        = _snapshot.MultiSeasonShows.Select(x => x.Copy()).ToList();
        s.RipDiscsAtOnce          = _snapshot.RipDiscsAtOnce;
        s.MKVMerge_Defaults       = _snapshot.MKVMerge_Defaults;
        s.MKVMerge_Options        = _snapshot.MKVMerge_Options;
        s.RoboCopy_Defaults       = _snapshot.RoboCopy_Defaults;
        s.AlwaysConvertToHevc     = _snapshot.AlwaysConvertToHevc;
        s.GpuVendor               = _snapshot.GpuVendor;
        s.DefaultPreset           = _snapshot.DefaultPreset;
        s.NvencQualityFlags       = _snapshot.NvencQualityFlags;
        s.QsvQualityFlags         = _snapshot.QsvQualityFlags;
        s.SubRowDefaultBitRate    = _snapshot.SubRowDefaultBitRate;
        s.RecentFolderHistorySize = _snapshot.RecentFolderHistorySize;
        s.TitleCaseEnabled        = _snapshot.TitleCaseEnabled;
        s.TitleCaseAcronyms       = _snapshot.TitleCaseAcronyms
            .Split(',').Select(a => a.Trim()).Where(a => !string.IsNullOrEmpty(a)).ToList();
        s.ResolutionAppendEnabled         = _snapshot.ResolutionAppendEnabled;
        s.ResolutionVerifyAlways          = _snapshot.ResolutionVerifyAlways;
        s.AutoCorrectResolutionMismatch   = _snapshot.AutoCorrectResolutionMismatch;
        s.WriteLogFiles           = _snapshot.WriteLogFiles;
        s.MkvMergeVerbose         = _snapshot.MkvMergeVerbose;
        s.FfmpegVerboseLogging    = _snapshot.FfmpegVerboseLogging;
        s.RipVerboseLogging       = _snapshot.RipVerboseLogging;
        s.FfmpegLogLevel          = _snapshot.FfmpegLogLevel;
        s.DisableMoveCompleted    = _snapshot.DisableMoveCompleted;

        DialogResult = false;
        Close();
    }

    // ── Rip tab — lookup sources ─────────────────────────────────────
    // The list is a working copy, saved by OK and dropped by Cancel (Andy,
    // 2026-12-08). Each row holds its own key: with none, the row's box
    // takes a pasted key and its button is Set, which asks the site whether
    // it accepts the key and keeps it only if it does, saying so in a popup.
    // With a key, the row shows it masked and its button is Remove, which
    // clears it and unticks the source. Only Set changes a key: text left in
    // a row's box without it is not saved (Q-T2). A source with no key can't
    // be ticked. The highlighted row's hint, where to get its key, is under
    // the list.

    private readonly ObservableCollection<SourceRow> _sources = new();

    private void SourceList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var row = SourceList.SelectedItem as SourceRow;
        SourceKeyHint.Text = row?.Setting.Source switch
        {
            MatchSource.Tmdb => "TMDB key: your own TMDB API Read Access Token, from your account's API settings on themoviedb.org (not the shorter API Key).",
            MatchSource.Tvdb => "TheTVDB key: your own TheTVDB API key, from the API Keys page of your account on thetvdb.com.",
            _                => "",
        };
        UpdateMoveButtons();
    }

    // Up greyed on the top row, Down on the bottom one.
    private void UpdateMoveButtons()
    {
        BtnSourceUp.IsEnabled   = SourceList.SelectedIndex > 0;
        BtnSourceDown.IsEnabled = SourceList.SelectedIndex >= 0 && SourceList.SelectedIndex < _sources.Count - 1;
    }

    // Typing in a row's key box highlights that row, so the hint under the
    // list is always the row's being typed in.
    private void SourceKey_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is SourceRow row)
            SourceList.SelectedItem = row;
    }

    // Enter in a row's key box is Set, not the window's OK.
    private void SourceKey_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || ((FrameworkElement)sender).DataContext is not SourceRow row) return;
        e.Handled = true;
        SetKey(row);
    }

    private void SourceKeyButton_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not SourceRow row) return;
        SourceList.SelectedItem = row;
        if (row.HasKey)
            row.SetKey("");
        else
            SetKey(row);
    }

    // The window waits while the site is asked. If it is closed meanwhile,
    // the answer is dropped with it.
    private async void SetKey(SourceRow row)
    {
        var key = row.Entry.Trim();
        if (key.Length == 0)
        {
            MessageDialog.Show(this, $"Paste your {row.Label} key into its row first, then Set.", "Set Key", DialogIcon.Information);
            return;
        }

        IsEnabled = false;
        string message;
        DialogIcon icon;
        try
        {
            await Lookup.VerifyAsync(row.Setting.Source, key);
            row.SetKey(key);
            (message, icon) = ($"{row.Label} accepted the key. Tick {row.Label} to use it.", DialogIcon.Information);
        }
        catch (LookupException ex)
        {
            (message, icon) = ex.KeyRefused
                ? ($"{row.Label} refused the key, so it was not set.", DialogIcon.Error)
                : ($"The key could not be checked, so it was not set.\n\n{ex.Message}", DialogIcon.Warning);
        }
        finally
        {
            IsEnabled = true;
        }
        if (IsVisible)
            MessageDialog.Show(this, message, "Set Key", icon);
    }

    private void SourceUp_Click(object sender, RoutedEventArgs e)   => MoveSource(-1);
    private void SourceDown_Click(object sender, RoutedEventArgs e) => MoveSource(+1);

    private void MoveSource(int by)
    {
        var at = SourceList.SelectedIndex;
        if (at < 0 || at + by < 0 || at + by >= _sources.Count) return;
        _sources.Move(at, at + by);
        SourceList.SelectedIndex = at + by;
        // The list keeps the moved row selected, so SelectionChanged
        // doesn't fire for it: the buttons are set here.
        UpdateMoveButtons();
    }

    // One row of the sources box: a copy of the setting it edits, and the
    // text in its key box while it has no key.
    private sealed class SourceRow(LookupSourceSetting setting) : INotifyPropertyChanged
    {
        public LookupSourceSetting Setting { get; } = setting;

        public string Label  => Lookup.Label(Setting.Source);
        public bool   HasKey => Setting.Key.Length > 0;
        public string Entry  { get; set; } = "";

        // A card number's look: four groups, only the last four characters
        // clear, the same length whatever the key's.
        public string Masked =>
            "•••• •••• •••• " + (Setting.Key.Length > 4 ? Setting.Key[^4..] : Setting.Key);

        public Visibility EntryVisibility  => HasKey ? Visibility.Collapsed : Visibility.Visible;
        public Visibility MaskedVisibility => HasKey ? Visibility.Visible   : Visibility.Collapsed;
        public string     ButtonText       => HasKey ? "Remove" : "Set";

        public bool Active
        {
            get => Setting.Active && HasKey;
            set { Setting.Active = value; Changed(nameof(Active)); }
        }

        // A key removed unticks the source and empties the row's box.
        public void SetKey(string key)
        {
            Setting.Key = key;
            if (!HasKey) Setting.Active = false;
            Entry = "";
            foreach (var name in new[] { nameof(HasKey), nameof(Entry), nameof(Masked), nameof(EntryVisibility),
                                         nameof(MaskedVisibility), nameof(ButtonText), nameof(Active) })
                Changed(name);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    // ── Rip tab — discs that span multiple seasons ───────────────────
    // A working copy, saved by OK and dropped by Cancel, like the sources.
    // Shows are added from Find's list; here they are only removed.

    private readonly ObservableCollection<MultiSeasonShow> _multiSeason = new();

    private void MultiSeasonRemove_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not MultiSeasonShow show) return;
        _multiSeason.Remove(show);
        UpdateMultiSeasonEmpty();
    }

    // The list hides when empty, with a line saying so in its place.
    private void UpdateMultiSeasonEmpty()
    {
        var empty = _multiSeason.Count == 0;
        MultiSeasonList.Visibility  = empty ? Visibility.Collapsed : Visibility.Visible;
        MultiSeasonEmpty.Visibility = empty ? Visibility.Visible   : Visibility.Collapsed;
    }

    // ── Encode tab — GPU Vendor panel swap ───────────────────────────
    // When the vendor changes, show the matching settings panel and
    // hide the other. The panels are named PnlNvidia and PnlIntel.
    // Visibility.Collapsed removes the panel from layout entirely —
    // it takes no space, which is what we want here.
    private void CbxGpuVendor_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Guard: controls may not be initialised yet during InitializeComponent.
        if (PnlNvidia == null || PnlIntel == null) return;

        var isIntel = CbxGpuVendor.SelectedItem as string == "Intel";
        PnlNvidia.Visibility = isIntel ? Visibility.Collapsed : Visibility.Visible;
        PnlIntel.Visibility  = isIntel ? Visibility.Visible   : Visibility.Collapsed;
    }

    // ── Run tab — logging enable/disable chain ───────────────────────
    // Write Log Files is the master toggle for both logging verbosity
    // checkboxes. mkvmerge verbose applies to remux; ffmpeg verbose
    // applies to transcode. ffmpeg verbose also gates the log level
    // dropdown.

    private void ChkResolutionVerifyAlways_Changed(object sender, RoutedEventArgs e)
    {
        var verifyOn = ChkResolutionVerifyAlways.IsChecked == true;
        ChkAutoCorrectResolutionMismatch.IsEnabled = verifyOn;
        if (!verifyOn)
            ChkAutoCorrectResolutionMismatch.IsChecked = false;
    }

    private void ChkWriteLogFiles_Changed(object sender, RoutedEventArgs e)
    {
        var writeOn = ChkWriteLogFiles.IsChecked == true;
        ChkMkvMergeVerbose.IsEnabled      = writeOn;
        ChkFfmpegVerboseLogging.IsEnabled = writeOn;
        ChkRipVerboseLogging.IsEnabled    = writeOn;
        if (!writeOn)
        {
            ChkMkvMergeVerbose.IsChecked      = false;
            ChkFfmpegVerboseLogging.IsChecked = false;
            ChkRipVerboseLogging.IsChecked    = false;
            CbxFfmpegLogLevel.IsEnabled       = false;
        }
    }

    private void ChkMkvMergeVerbose_Changed(object sender, RoutedEventArgs e)
    {
        // No dependent controls — handler exists so the checkbox's
        // Checked/Unchecked events can be wired in XAML symmetrically
        // with the other logging checkboxes. SaveSettings picks up the
        // new value when the dialog is OK'd.
    }

    private void ChkFfmpegVerboseLogging_Changed(object sender, RoutedEventArgs e)
    {
        var verboseOn = ChkFfmpegVerboseLogging.IsChecked == true;
        CbxFfmpegLogLevel.IsEnabled = verboseOn;
        if (!verboseOn)
            CbxFfmpegLogLevel.SelectedItem = "verbose";
    }

    // ── Input validation ─────────────────────────────────────────────
    private void DigitsOnly_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
    {
        e.Handled = !Regex.IsMatch(e.Text, @"^[0-9]+$");
    }

    // ── Where buttons ────────────────────────────────────────────────
    private void WhereMPV_Click(object sender, RoutedEventArgs e)           => TbxMPV.Text          = RunWhere("mpv");
    private void WhereSubtitleEdit_Click(object sender, RoutedEventArgs e)  => TbxSubtitleEdit.Text = RunWhere("SubtitleEdit");
    private void WhereFFmpeg_Click(object sender, RoutedEventArgs e)        => TbxFFmpeg.Text       = RunWhere("ffmpeg");
    private void WhereFFprobe_Click(object sender, RoutedEventArgs e)       => TbxFFprobe.Text      = RunWhere("ffprobe");
    private void WhereMKVPropEdit_Click(object sender, RoutedEventArgs e)   => TbxMKVPropEdit.Text  = RunWhere("mkvpropedit");
    private void WhereMKVMerge_Click(object sender, RoutedEventArgs e)      => TbxMKVMerge.Text     = RunWhere("mkvmerge");
    private void WhereMakeMKV_Click(object sender, RoutedEventArgs e)       => TbxMakeMKV.Text      = RunWhere("makemkvcon64");

    // ── Browse buttons ───────────────────────────────────────────────
    private void BrowseMPV_Click(object sender, RoutedEventArgs e)          => TbxMPV.Text          = BrowseForExe() ?? TbxMPV.Text;
    private void BrowseSubtitleEdit_Click(object sender, RoutedEventArgs e) => TbxSubtitleEdit.Text = BrowseForExe() ?? TbxSubtitleEdit.Text;
    private void BrowseFFmpeg_Click(object sender, RoutedEventArgs e)       => TbxFFmpeg.Text       = BrowseForExe() ?? TbxFFmpeg.Text;
    private void BrowseFFprobe_Click(object sender, RoutedEventArgs e)      => TbxFFprobe.Text      = BrowseForExe() ?? TbxFFprobe.Text;
    private void BrowseMKVPropEdit_Click(object sender, RoutedEventArgs e)  => TbxMKVPropEdit.Text  = BrowseForExe() ?? TbxMKVPropEdit.Text;
    private void BrowseMKVMerge_Click(object sender, RoutedEventArgs e)     => TbxMKVMerge.Text     = BrowseForExe() ?? TbxMKVMerge.Text;
    private void BrowseMakeMKV_Click(object sender, RoutedEventArgs e)      => TbxMakeMKV.Text      = BrowseForExe() ?? TbxMakeMKV.Text;

    // ── Helpers ──────────────────────────────────────────────────────

    // Runs "where <toolName>" via cmd.exe and returns the first result line,
    // or an empty string if the tool is not on PATH.
    private static string RunWhere(string toolName)
    {
        try
        {
            var startInfo = new ProcessStartInfo("cmd.exe", $"/C where {toolName}")
            {
                CreateNoWindow         = true,
                UseShellExecute        = false,
                RedirectStandardOutput = true
            };
            using var process = Process.Start(startInfo);
            var result = process?.StandardOutput.ReadLine() ?? "";
            process?.WaitForExit();
            return result.Trim();
        }
        catch { return ""; }
    }

    // Opens a file browser dialog and returns the selected path, or null on cancel.
    private static string? BrowseForExe()
    {
        var dialog = new OpenFileDialog
        {
            Title            = "Find Program Path",
            InitialDirectory = @"C:\",
            Filter           = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
            FilterIndex      = 1,
            RestoreDirectory = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
