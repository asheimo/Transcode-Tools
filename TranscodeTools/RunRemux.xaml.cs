// ============================================================
// RunRemux.xaml.cs
// ------------------------------------------------------------
// Code-behind for the Run processing window.
//
// Responsibilities:
//   - Populate the TreeView with folders (and optionally files)
//     from the input directory
//   - Process checked items when Start is clicked:
//       * Files with a settings record → run the command built from it
//       * Files without one → Remux copies them (FileCopy); Transcode
//         runs from defaults
//     Each file is written to <Output>\Processing\ and moved into
//     place only when it finishes cleanly; output files that already
//     exist are asked about once, at Start
//   - Stream live process output to the log TextBox
//   - Check a transcode wrote the whole film, and ask when the run ends
//     whether to keep one that came out short
//   - Color each file's and folder's row by how it ended
//   - Cancel the running process when Cancel is clicked
// ============================================================

using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace TranscodeTools;

public partial class RunRemux : Window
{
    // ── State passed in from MainWindow ──────────────────────────────
    private readonly string _inputDirectory;
    private readonly string _outputDirectory;
    private readonly bool   _isTranscodeMode;

    // ── Processing state ─────────────────────────────────────────────
    private Process?         _currentProcess;
    private bool             _cancelRequested;
    private CancellationTokenSource _copyCancel = new();   // the run's; stops a copy
    private bool             _isRunning;

    // What the OUTPUT box shows (RunOutput). Any thread may add to it.
    private readonly RunOutput _output;

    // ── Parallel move infrastructure ──────────────────────────────────
    // As each selected folder's files have all run, its name
    // (relative to Input: a movie folder, or "Show\Season 01") is enqueued
    // here and the move worker picks it up immediately — moves run in
    // parallel with ongoing processing of other folders.
    //
    // ConcurrentQueue is thread-safe for simultaneous enqueue (processing
    // loop) and dequeue (move worker) without needing a lock.
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _moveQueue = new();

    // Folders queued or being moved, so Cancel says it is waiting for them
    // only when it is.
    private int _movesPending;

    // The long-lived move worker task, started at the same time as the
    // processing loop and awaited after it finishes.
    private Task? _moveWorkerTask;

    // Signals the move worker that no more folders will be enqueued
    // (either the run completed normally or was cancelled).
    // The worker drains any remaining queue entries before exiting.
    private volatile bool _processingComplete;

    // Per-folder file lists — built before the loop starts, keyed on the
    // selected folder (movie folder or show season folder).
    // _folderFiles:    the files queued for that folder, by name.
    // _folderFileDone: incremented after each ProcessFileAsync completes.
    // When Done == the folder's file count, FinishFolder settles its move.
    private readonly Dictionary<string, List<string>> _folderFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int>          _folderFileDone = new(StringComparer.OrdinalIgnoreCase);

    // The joined titles of the run: the files each is made from, by
    // "Folder\File.mkv". They move to Completed\ in its place.
    private readonly Dictionary<string, IReadOnlyList<string>> _joinedParts = new(StringComparer.OrdinalIgnoreCase);

    // Clashes with Completed\, settled by the one prompt at Start.
    // _overwriteFiles: "Folder\File.mkv" paths the user agreed to overwrite.
    //                  Only these may replace a file in Completed\ — one that
    //                  appears there during the run fails its folder instead.
    // _heldFolders:    folders the user chose to leave in Input (answered No).
    private readonly HashSet<string> _overwriteFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _heldFolders    = new(StringComparer.OrdinalIgnoreCase);

    // Output files already present that the user chose to overwrite
    // (Continue at Start). Only these may be replaced when a finished file
    // moves into place.
    private readonly HashSet<string> _overwriteOutputs = new(StringComparer.OrdinalIgnoreCase);

    // Each file is written here under the Output folder and moved into
    // place only when it finishes cleanly. In the global exclusion list.
    internal const string StagingFolderName = "Processing";

    // mkvmerge's exit code for a finished file with warnings.
    private const int MkvMergeWarningsExitCode = 1;

    // How a file ended, least serious first: the most serious one colours its
    // folder (Andy, 2026-12-17). Each has a brush in RunRemux.xaml, named
    // <state>Row.
    private enum RowState
    {
        Done,
        Left,     // done, but the user said No to overwriting in Completed\
        Kept,     // a short file was kept, or a join finished with a warning
        Failed,
    }

    // Of the files that ran: how each ended, by folder then file name, and its
    // row in the tree, by "Folder\File.mkv".
    private readonly Dictionary<string, Dictionary<string, RowState>> _fileStates = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TreeViewItem> _fileItems = new(StringComparer.OrdinalIgnoreCase);

    // Why the file being processed failed, for its row.
    private string _failure = "";

    // The tree shows a finished run. Start then reads Refresh, which lists the
    // folders again: what moved is gone from them (Andy, 2026-12-17).
    private bool _showingResults;

    // Transcodes that came out short, kept in Processing\ until the run ends
    // and the user is asked about each.
    private readonly List<ShortFile> _shortFiles = new();
    private sealed record ShortFile(RunFileNode File, long Written, long Expected)
    {
        public string Count => $"{Written:N0} of {Expected:N0} frames written";
    }

    // A command ready to run. ExpectedFrames: what a whole transcode writes,
    // null when that isn't known or isn't checked.
    // BitDepth: a transcode's output, "8-bit" or "10-bit".
    private sealed record RunCommand(string Command, long? ExpectedFrames = null, double SourceSeconds = 0, string BitDepth = "");

    // The window has closed, so nothing more can be asked.
    private bool _closed;

    // Test Mode, read once at Start so every file of the run agrees.
    private bool _testMode;

    // Files whose settings record can't run as it stands (saved for the
    // other GPU, or unreadable), keyed "Folder\File.mkv", with the reason.
    // While any exist, Show Files is switched on and locked, and those
    // files are greyed so they can't be ticked (Andy, 2026-11-29).
    private Dictionary<string, string> _blockedFiles = new(StringComparer.OrdinalIgnoreCase);
    private bool _showFilesLocked;

    // Maps selected folder name → RunFolderNode so the move worker can
    // retrieve the TreeItem reference for colour updates. Built at run start.
    private readonly Dictionary<string, RunFolderNode> _folderNodes = new(StringComparer.OrdinalIgnoreCase);

    // ── Log file state ────────────────────────────────────────────────
    // Timestamp folder created once per run — shared across all files.
    // _currentLogPath tracks the log file for the file currently processing,
    // so View Log can open it after the run completes.
    // _lastRunLogPaths maps FolderName\FileName → log path for right-click.
    private string           _runTimestamp       = "";
    private string?          _currentLogPath;
    private readonly Dictionary<string, string> _lastRunLogPaths = new();

    // Suppresses SelectAll sync while PopulateFolderTree rebuilds the tree,
    // preventing spurious check/uncheck events from resetting SelectAllCheckBox.
    private bool             _suppressSelectAllSync;

    // The run on the job tracker, and the one this window opened to continue.
    private TrackedJob? _tracked;
    private readonly TrackedJob? _continued;

    // ── Constructor ──────────────────────────────────────────────────
    // Receives the current state from MainWindow so the Run window
    // knows where to look for files and settings.
    // continued: a run cut off last time, which carries on as the window
    // opens (InterruptedJobs).
    internal RunRemux(string inputDirectory, string outputDirectory, bool isTranscodeMode, TrackedJob? continued = null)
    {
        InitializeComponent();
        _continued = continued;
        _output = new RunOutput(OutputLog);

        _inputDirectory  = inputDirectory;
        _outputDirectory = outputDirectory;
        _isTranscodeMode = isTranscodeMode;

        // Update window title to match mode
        Title = isTranscodeMode ? "Run Transcode" : "Run Remux";

        Closed += (_, _) =>
        {
            _closed = true;
            _output.Stop();
            RunCompleted?.Invoke(this, EventArgs.Empty);
        };
    }

    // Raised when the Run window closes. MainWindow subscribes to this
    // to trigger a folder tree refresh after a run.
    public event EventHandler? RunCompleted;

    // ── Window loaded ─────────────────────────────────────────────────
    private void RunRemux_Loaded(object sender, RoutedEventArgs e)
    {
        if (!AppSettings.Instance.WriteLogFiles)
            OutputLog.ContextMenu = null;
        PopulateFolderTree();
        if (_continued != null) App.Forget(ContinueAsync(_continued));
    }

    // ── Output folder completion check ────────────────────────────────
    // Called after PopulateFolderTree() to async-check which folders/files
    // already exist in the output directory. Appends a green ✓ to any
    // folder where every input .mkv has a matching output file, and to
    // each individual file that already exists (when Show Files is on).
    //
    // Runs entirely on a background thread — only the final UI updates
    // marshal back via Dispatcher. The window opens instantly; checkmarks
    // appear within a second or two even on network paths.
    //
    // Called with fire-and-forget (_ = CheckOutputFolderAsync()) so it
    // doesn't block the UI thread. A CancellationToken lets a subsequent
    // PopulateFolderTree() call (e.g. Show Files toggle) abort any
    // in-progress scan before starting a new one.
    private CancellationTokenSource? _outputCheckCts;

    private void StartOutputCheck()
    {
        // Cancel any previous scan that's still running
        _outputCheckCts?.Cancel();
        _outputCheckCts = new CancellationTokenSource();
        _ = CheckOutputFolderAsync(_outputCheckCts.Token);
    }

    private async Task CheckOutputFolderAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_outputDirectory) ||
            !Directory.Exists(_outputDirectory)) return;

        var showFiles = await Dispatcher.InvokeAsync(() => ShowFilesCheckBox.IsChecked == true);

        // Snapshot the tree nodes we need to check — on the UI thread,
        // before we go async. We collect (node, inputRelativePath) pairs.
        var folderChecks = new List<(TreeViewItem treeItem, string relPath, bool hasFileChildren)>();

        await Dispatcher.InvokeAsync(() =>
        {
            foreach (TreeViewItem topItem in FolderTree.Items)
            {
                if (topItem.Header is CheckBox)
                {
                    // Movie — single selectable node
                    if (topItem.Tag is RunFolderNode node)
                        folderChecks.Add((topItem, node.FolderName, topItem.Items.Count > 0 && showFiles));
                }
                else
                {
                    // TV show — iterate season children
                    foreach (TreeViewItem seasonItem in topItem.Items)
                    {
                        if (seasonItem.Tag is RunFolderNode sNode)
                            folderChecks.Add((seasonItem, sNode.FolderName, seasonItem.Items.Count > 0 && showFiles));
                    }
                }
            }
        });

        if (ct.IsCancellationRequested) return;

        // For each folder: check on a background thread, update UI after
        foreach (var (treeItem, relPath, hasFileChildren) in folderChecks)
        {
            if (ct.IsCancellationRequested) return;

            var outputFolder = Path.Combine(_outputDirectory, relPath);

            // ── Background work: collect file name sets ───────────────
            HashSet<string>? outputFiles = null;
            string[]?        inputMkvs   = null;

            await Task.Run(() =>
            {
                try
                {
                    inputMkvs = JoinedTitles.List(_inputDirectory, relPath, _isTranscodeMode)
                        .SelectMany(title => title.OutputFiles)
                        .ToArray();
                }
                catch { inputMkvs = Array.Empty<string>(); }

                if (Directory.Exists(outputFolder))
                {
                    try
                    {
                        outputFiles = new HashSet<string>(
                            Directory.GetFiles(outputFolder, "*.mkv")
                                .Select(Path.GetFileName)
                                .Where(f => f != null)
                                .Select(f => f!),
                            StringComparer.OrdinalIgnoreCase);
                    }
                    catch { outputFiles = new HashSet<string>(); }
                }
                else
                {
                    outputFiles = new HashSet<string>();
                }
            }, ct);

            if (ct.IsCancellationRequested) return;
            if (inputMkvs == null || outputFiles == null) continue;

            var allPresent = inputMkvs.Length > 0 &&
                             inputMkvs.All(f => outputFiles.Contains(f));

            // ── Update folder checkbox label ──────────────────────────
            await Dispatcher.InvokeAsync(() =>
            {
                if (ct.IsCancellationRequested) return;
                SetFolderCheckmark(treeItem, allPresent);

                // ── Update individual file children (Show Files mode) ──
                if (!hasFileChildren) return;
                foreach (TreeViewItem fileItem in treeItem.Items)
                {
                    if (fileItem.Tag is RunFileNode fileNode)
                    {
                        var exists = fileNode.OutputFiles.All(outputFiles!.Contains);
                        SetFileCheckmark(fileItem, exists);
                    }
                }
            });
        }
    }

    // Appends or removes the ✓ suffix on a folder's CheckBox content.
    // The CheckBox Content is a plain string — we swap it in place.
    private static void SetFolderCheckmark(TreeViewItem treeItem, bool complete)
    {
        if (treeItem.Header is not CheckBox cb) return;

        // Extract raw text regardless of whether Content is already a StackPanel
        var text = cb.Content is string s ? s
                 : cb.Content is StackPanel sp && sp.Children.Count > 0 &&
                   sp.Children[0] is TextBlock tb ? tb.Text
                 : (cb.Content as string) ?? "";

        if (text.EndsWith(" \u2713")) text = text[..^2];

        // Build a StackPanel so only the \u2713 is amber — folder name stays default colour
        if (complete)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(new TextBlock
            {
                Text       = text,
                Foreground = (Brush)Application.Current.FindResource("ForegroundColor")
            });
            panel.Children.Add(new TextBlock
            {
                Text       = " \u2713",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE08A"))
            });
            cb.Content = panel;
        }
        else
        {
            cb.Content    = text;
            cb.Foreground = (Brush)Application.Current.FindResource("ForegroundColor");
        }
    }

    // Appends or removes the amber \u2713 suffix on a file's CheckBox content.
    private static void SetFileCheckmark(TreeViewItem fileItem, bool exists)
    {
        if (fileItem.Header is not CheckBox cb) return;

        // Extract raw text regardless of whether Content is already a StackPanel
        var text = cb.Content is string s2 ? s2
                 : cb.Content is StackPanel sp2 && sp2.Children.Count > 0 &&
                   sp2.Children[0] is TextBlock tb2 ? tb2.Text
                 : (cb.Content as string) ?? "";

        if (text.EndsWith(" \u2713")) text = text[..^2];

        if (exists)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(new TextBlock
            {
                Text       = text,
                Foreground = (Brush)Application.Current.FindResource("ForegroundColor")
            });
            panel.Children.Add(new TextBlock
            {
                Text       = " \u2713",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE08A"))
            });
            cb.Content = panel;
        }
        else
        {
            cb.Content    = text;
            cb.Foreground = (Brush)Application.Current.FindResource("ForegroundColor");
        }
    }

    // ── Populate the TreeView ─────────────────────────────────────────
    // Movies appear as single checkbox nodes.
    // TV shows appear as expandable nodes with season children.
    // In show-files mode, each selectable node further expands to show
    // its .mkv files with green background if settings exist.
    private void PopulateFolderTree()
    {
        FolderTree.Items.Clear();
        _showingResults  = false;
        StartBtn.Content = "Start";

        // Nothing in the new tree is ticked.
        _suppressSelectAllSync      = true;
        SelectAllCheckBox.IsChecked = false;
        _suppressSelectAllSync      = false;

        if (string.IsNullOrWhiteSpace(_inputDirectory) ||
            !Directory.Exists(_inputDirectory)) return;

        // Blocked files can only be shown, and left unticked, as files.
        // Ticking Show Files raises its Changed event, which builds the
        // tree again.
        _blockedFiles    = FindBlockedFiles();
        _showFilesLocked = _blockedFiles.Count > 0;
        ShowFilesCheckBox.IsEnabled = !_showFilesLocked && !_isRunning;
        ShowFilesCheckBox.ToolTip   = _showFilesLocked
            ? "On while files with settings that need saving again are listed (red)."
            : null;
        if (_showFilesLocked && ShowFilesCheckBox.IsChecked != true)
        {
            ShowFilesCheckBox.IsChecked = true;
            return;
        }

        var showFiles = ShowFilesCheckBox.IsChecked == true;

        try
        {
            var folders = Directory.GetDirectories(_inputDirectory)
                .Select(Path.GetFileName)
                .Where(name => name != null && !ExcludedFolders.Contains(name))
                .OrderBy(name => name);

            foreach (var folderName in folders)
            {
                if (folderName == null) continue;

                var folderPath  = Path.Combine(_inputDirectory, folderName);
                var subFolders  = Directory.GetDirectories(folderPath);

                if (subFolders.Length > 0)
                {
                    // ── TV show: non-selectable header with season children ──
                    var showItem = new TreeViewItem
                    {
                        Header = new TextBlock
                        {
                            Text       = folderName,
                            FontSize   = 13,
                            Foreground = (System.Windows.Media.Brush)Application.Current
                                            .FindResource("ForegroundColor")
                        }
                    };

                    foreach (var seasonPath in subFolders.OrderBy(s => s))
                    {
                        var seasonName = Path.GetFileName(seasonPath);
                        if (seasonName == null) continue;

                        // FolderPath for TV is "Show\Season" relative to input
                        var relativePath = Path.Combine(folderName, seasonName);
                        var seasonNode   = new RunFolderNode { FolderName = relativePath };
                        var seasonItem   = BuildFolderTreeItem(
                            seasonNode, relativePath, seasonName, showFiles);

                        showItem.Items.Add(seasonItem);
                    }

                    if (ShowFolder.HasOwnFiles(folderPath))
                        showItem.Items.Add(BuildFolderTreeItem(
                            new RunFolderNode { FolderName = folderName },
                            folderName, ShowFolder.OwnFilesLabel, showFiles));

                    FolderTree.Items.Add(showItem);
                }
                else
                {
                    // ── Movie: single selectable checkbox node ────────────
                    var folderNode = new RunFolderNode { FolderName = folderName };
                    var treeItem   = BuildFolderTreeItem(
                        folderNode, folderName, folderName, showFiles);
                    FolderTree.Items.Add(treeItem);
                }
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Error reading input directory: {ex.Message}");
        }

        // Async background check — appends ✓ to folders/files already in output.
        // Fire-and-forget; any previous scan is cancelled before starting a new one.
        StartOutputCheck();
    }

    // Builds a TreeViewItem for a selectable folder (movie or TV season).
    // folderRelativePath — path relative to input dir (e.g. "Show\Season 01")
    // displayName        — label shown on the checkbox (e.g. "Season 01")
    private TreeViewItem BuildFolderTreeItem(RunFolderNode node, string folderRelativePath,
                                              string displayName, bool showFiles)
    {
        var checkBox = new CheckBox
        {
            Content    = displayName,
            FontSize   = 13,
            Foreground = (Brush)Application.Current.FindResource("ForegroundColor"),
            Tag        = node
        };
        checkBox.Checked   += FolderCheckBox_Checked;
        checkBox.Unchecked += FolderCheckBox_Unchecked;

        var treeItem = new TreeViewItem
        {
            Header = checkBox,
            Tag    = node
        };

        // Store the TreeViewItem on the node so the move worker can colour it
        // directly via Dispatcher without having to search the visual tree.
        node.TreeItem = treeItem;

        if (!showFiles) return treeItem;

        // ── File children (show files mode only) ─────────────────────
        try
        {
            foreach (var title in JoinedTitles.List(_inputDirectory, folderRelativePath, _isTranscodeMode))
            {
                var fileName     = title.FileName;
                var nameNoExt    = Path.GetFileNameWithoutExtension(fileName);
                var settingsFile = FileSettings.PathFor(_inputDirectory, _isTranscodeMode,
                                                        folderRelativePath, fileName);
                var hasSettings  = File.Exists(settingsFile);
                var blocked      = _blockedFiles.TryGetValue(Path.Combine(folderRelativePath, fileName),
                                                             out var reason);

                var fileNode = new RunFileNode
                {
                    FolderName  = folderRelativePath,
                    Title       = title,
                    HasSettings = hasSettings
                };

                var fileCheckBox = new CheckBox
                {
                    Content    = nameNoExt,
                    FontSize   = 12,
                    Foreground = (Brush)Application.Current.FindResource("ForegroundColor"),
                    Background = blocked ? BlockedBrush : hasSettings ? Brushes.Green : Brushes.White,
                    IsEnabled  = !blocked,
                    ToolTip    = reason ?? RowsTip(fileNode),
                    Tag        = fileNode
                };
                // A disabled control shows no tooltip unless told to.
                ToolTipService.SetShowOnDisabled(fileCheckBox, true);
                fileCheckBox.Checked   += FileCheckBox_Changed;
                fileCheckBox.Unchecked += FileCheckBox_Changed;

                var fileItem = new TreeViewItem
                {
                    Header = fileCheckBox,
                    Tag    = fileNode
                };

                treeItem.Items.Add(fileItem);
            }
        }
        catch { /* Skip folders we can't read */ }

        return treeItem;
    }

    // What a joined title is made from, or a split one makes.
    private static string? RowsTip(RunFileNode file) =>
        file.IsJoined ? "Joins:\n"       + string.Join("\n", file.SourceFiles)
      : file.IsSplit  ? "Splits into:\n" + string.Join("\n", file.OutputFiles)
      : null;

    private static readonly Brush BlockedBrush =
        new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E53935"));

    // Reads the settings record of every file in the Input folder's
    // selectable folders (movie, show and season folders) and returns
    // the files whose record blocks them, with the reason. Records only:
    // no ffprobe, so this stays quick.
    private Dictionary<string, string> FindBlockedFiles()
    {
        var blocked = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var selectable = Directory.GetDirectories(_inputDirectory)
                .Where(path => !ExcludedFolders.Contains(Path.GetFileName(path)))
                .SelectMany(path => Directory.GetDirectories(path) is { Length: > 0 } seasons
                    ? seasons.Select(season => Path.Combine(Path.GetFileName(path), Path.GetFileName(season)))
                             .Append(Path.GetFileName(path))
                    : [Path.GetFileName(path)]);

            foreach (var folder in selectable)
            {
                foreach (var (fileName, _, _) in JoinedTitles.List(_inputDirectory, folder, _isTranscodeMode))
                {
                    var record   = FileSettings.PathFor(_inputDirectory, _isTranscodeMode, folder, fileName);
                    if (File.Exists(record) && FileSettings.Problem(record, _isTranscodeMode) is { } problem)
                        blocked[Path.Combine(folder, fileName)] = problem;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppendLog($"Error reading input directory: {ex.Message}");
        }
        return blocked;
    }

    // ── Folder checkbox cascade ───────────────────────────────────────
    // Checking a folder checks all its file children automatically.
    private void FolderCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        SetChildCheckBoxes(sender, true);
        SyncSelectAllCheckBox();
    }

    private void FolderCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        SetChildCheckBoxes(sender, false);
        SyncSelectAllCheckBox();
    }

    private void SetChildCheckBoxes(object sender, bool isChecked)
    {
        if (sender is not CheckBox cb) return;
        var treeItem = FindAncestor<TreeViewItem>(cb as DependencyObject);
        if (treeItem == null) return;

        // A greyed (blocked) file is never ticked.
        foreach (TreeViewItem child in treeItem.Items)
        {
            if (child.Header is CheckBox { IsEnabled: true } childCb)
                childCb.IsChecked = isChecked;
        }
    }

    // ── Show files toggle ─────────────────────────────────────────────
    private void ShowFilesCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        PopulateFolderTree();
        SyncTestModeCheckBox();
    }

    // ── Select All checkbox ───────────────────────────────────────────
    // Checks or unchecks every selectable folder/season checkbox in the tree.
    // File children cascade automatically via FolderCheckBox_Checked/Unchecked.
    // _suppressSelectAllSync prevents the individual checkbox change events
    // from immediately re-evaluating and fighting back against this bulk set.
    private void SelectAll_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressSelectAllSync) return;
        var isChecked = SelectAllCheckBox.IsChecked == true;

        _suppressSelectAllSync = true;
        try
        {
            SetAllFolderCheckBoxes(FolderTree.Items, isChecked);
        }
        finally
        {
            _suppressSelectAllSync = false;
        }
    }

    // Prevents the user from landing on the indeterminate state via clicking.
    // IsThreeState="True" is needed so SyncSelectAllCheckBox can set null
    // programmatically to show a mixed state, but when the user clicks through
    // checked → indeterminate we immediately push it to unchecked instead.
    private void SelectAllIndeterminate_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressSelectAllSync) return;
        _suppressSelectAllSync = true;
        try
        {
            SelectAllCheckBox.IsChecked = false;
            SetAllFolderCheckBoxes(FolderTree.Items, false);
        }
        finally
        {
            _suppressSelectAllSync = false;
        }
    }

    // Walks the TreeView item collection recursively and sets every CheckBox
    // header to the given state. TV show headers are plain TextBlocks (not
    // checkboxes) so they are skipped — only selectable season/movie nodes fire.
    private void SetAllFolderCheckBoxes(ItemCollection items, bool isChecked)
    {
        foreach (TreeViewItem item in items)
        {
            if (item.Header is CheckBox { IsEnabled: true } cb)
                cb.IsChecked = isChecked;

            if (item.Items.Count > 0)
                SetAllFolderCheckBoxes(item.Items, isChecked);
        }
    }

    // Syncs the Select All checkbox state after any individual folder checkbox
    // changes — all checked → checked; any unchecked → unchecked.
    // Called from FolderCheckBox_Checked and FolderCheckBox_Unchecked.
    private void SyncSelectAllCheckBox()
    {
        if (_suppressSelectAllSync) return;

        var allCheckBoxes = CollectAllFolderCheckBoxes(FolderTree.Items);
        if (allCheckBoxes.Count == 0) return;

        var allChecked  = allCheckBoxes.All(cb => cb.IsChecked == true);
        var noneChecked = allCheckBoxes.All(cb => cb.IsChecked != true);

        _suppressSelectAllSync = true;
        try
        {
            // Three-state: all checked → checked, none checked → unchecked,
            // mixed → indeterminate (IsThreeState must be true on the CheckBox).
            SelectAllCheckBox.IsChecked = allChecked ? true
                                        : noneChecked ? false
                                        : null;
        }
        finally
        {
            _suppressSelectAllSync = false;
        }

        SyncTestModeCheckBox();
    }

    // Fires when an individual file checkbox is checked or unchecked.
    private void FileCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        // Snapshot test mode state BEFORE SyncSelectAllCheckBox runs —
        // SyncTestModeCheckBox (called from within) will disable and clear
        // test mode if count != 1, so we'd never see IsChecked == true after.
        var testModeWasOn = TestModeCheckBox.IsChecked == true;

        SyncSelectAllCheckBox();

        // If test mode was on and a second file was just checked, warn and clear it.
        if (testModeWasOn && CountCheckedFileNodes(FolderTree.Items) > 1)
        {
            MessageBox.Show(
                "Test Mode can only be used with a single file.\n\nTest Mode has been unchecked.",
                "Test Mode",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            TestModeCheckBox.IsChecked = false;
        }
    }

    // Test Mode is only enabled when: transcode mode, individual files visible,
    // and exactly one file checkbox is checked.
    private void SyncTestModeCheckBox()
    {
        if (!_isTranscodeMode || ShowFilesCheckBox.IsChecked != true)
        {
            TestModeCheckBox.IsEnabled = false;
            TestModeCheckBox.IsChecked = false;
            return;
        }

        var count = CountCheckedFileNodes(FolderTree.Items);
        TestModeCheckBox.IsEnabled = count == 1;

        if (!TestModeCheckBox.IsEnabled)
            TestModeCheckBox.IsChecked = false;
    }

    // Counts file checkboxes (Tag = RunFileNode, Header = CheckBox) that are checked.
    private int CountCheckedFileNodes(ItemCollection items)
    {
        var count = 0;
        foreach (TreeViewItem item in items)
        {
            if (item.Tag is RunFileNode &&
                item.Header is CheckBox cb &&
                cb.IsChecked == true)
                count++;
            if (item.Items.Count > 0)
                count += CountCheckedFileNodes(item.Items);
        }
        return count;
    }

    private List<CheckBox> CollectAllFolderCheckBoxes(ItemCollection items)
    {
        var result = new List<CheckBox>();
        foreach (TreeViewItem item in items)
        {
            if (item.Header is CheckBox { IsEnabled: true } cb)
                result.Add(cb);
            if (item.Items.Count > 0)
                result.AddRange(CollectAllFolderCheckBoxes(item.Items));
        }
        return result;
    }

    // ── Start button ──────────────────────────────────────────────────
    // ── Start button ──────────────────────────────────────────────────
    private async void StartBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_isRunning) return;

        if (_showingResults)
        {
            PopulateFolderTree();
            SyncTestModeCheckBox();
            return;
        }

        var filesToProcess = GetCheckedFiles();
        if (filesToProcess.Count == 0)
        {
            MessageBox.Show("No folders or files selected.",
                "Nothing Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Output files that already exist are asked about first: Cancel
        // means nothing runs, so the Completed\ question would not matter.
        _testMode = _isTranscodeMode && TestModeCheckBox.IsChecked == true;
        if (!ConfirmOutputOverwrites(filesToProcess)) return;

        // Asked once, before anything runs: the clash is between files in
        // Input and files already in Completed\, both known now.
        _overwriteFiles.Clear();
        _heldFolders.Clear();
        if (!AppSettings.Instance.DisableMoveCompleted)
            AskAboutCompletedClashes(filesToProcess);

        _tracked = new TrackedJob
        {
            Kind               = _isTranscodeMode ? TrackedKind.Transcode : TrackedKind.Remux,
            Input              = _inputDirectory,
            Output             = _outputDirectory,
            Overwrite          = _overwriteOutputs.ToList(),
            OverwriteCompleted = _overwriteFiles.ToList(),
            HeldFolders        = _heldFolders.ToList(),
            TestMode           = _testMode,
            Items              = filesToProcess.Select(file => new TrackedItem { Name = TrackedName(file) }).ToList(),
        };
        await RunAsync(filesToProcess, [], []);
    }

    private static string TrackedName(RunFileNode file) => Path.Combine(file.FolderName, file.FileName);

    // ── Continuing a run ──────────────────────────────────────────────
    // Carries on a run that was cut off, with the answers given at its Start.
    // Everything not done runs again. A file that was done is still in Input
    // when the cut came before its folder's move, so it moves with the rest.
    private async Task ContinueAsync(TrackedJob job)
    {
        _tracked  = job;
        _testMode = job.TestMode;
        _overwriteOutputs.UnionWith(job.Overwrite);
        _overwriteFiles.UnionWith(job.OverwriteCompleted);
        _heldFolders.UnionWith(job.HeldFolders);

        var toRun = new List<RunFileNode>();
        var done  = new List<RunFileNode>();
        var notes = new List<string>();
        foreach (var folder in job.Items.GroupBy(item => Path.GetDirectoryName(item.Name)!, StringComparer.OrdinalIgnoreCase))
        {
            List<TitleFile> titles = Directory.Exists(Path.Combine(_inputDirectory, folder.Key))
                ? JoinedTitles.List(_inputDirectory, folder.Key, _isTranscodeMode)
                : [];
            foreach (var item in folder)
            {
                var isDone = item.Status == TrackedStatus.Done;
                if (titles.Find(t => t.FileName.Equals(Path.GetFileName(item.Name), StringComparison.OrdinalIgnoreCase)) is not { } title)
                {
                    if (!isDone) notes.Add($"  No longer in Input: {item.Name}");
                }
                else if (!isDone && _blockedFiles.TryGetValue(item.Name, out var reason))
                {
                    notes.Add($"  Not run: {item.Name}: {reason}");
                }
                else
                {
                    (isDone ? done : toRun).Add(new RunFileNode { FolderName = folder.Key, Title = title });
                }
            }
        }
        CheckForRun(toRun.Concat(done).ToList());
        await RunAsync(toRun, done, notes);
    }

    // Checks what a continued run covers, as it was at Start: whole folders,
    // or single files when it has only some of a folder's.
    private void CheckForRun(List<RunFileNode> files)
    {
        var folders = files.GroupBy(file => file.FolderName, StringComparer.OrdinalIgnoreCase).ToList();
        if (folders.Any(folder => folder.Count() < JoinedTitles.List(_inputDirectory, folder.Key, _isTranscodeMode).Count))
            ShowFilesCheckBox.IsChecked = true;   // lists the files

        BuildFolderNodeMap();
        var names = files.Select(TrackedName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in folders)
        {
            if (!_folderNodes.TryGetValue(folder.Key, out var node) || node.TreeItem is not { } folderItem) continue;
            if (folderItem.Parent is TreeViewItem show) show.IsExpanded = true;
            if (ShowFilesCheckBox.IsChecked != true)
            {
                ((CheckBox)folderItem.Header).IsChecked = true;
                continue;
            }
            folderItem.IsExpanded = true;
            foreach (TreeViewItem item in folderItem.Items)
                if (item is { Tag: RunFileNode file, Header: CheckBox box } && names.Contains(TrackedName(file)))
                    box.IsChecked = true;
        }
    }

    // ── The run ───────────────────────────────────────────────────────
    // doneFiles, notes: a continued run's files already done, and what to
    // say about the ones that can't run.
    private async Task RunAsync(List<RunFileNode> filesToProcess, List<RunFileNode> doneFiles, List<string> notes)
    {
        JobTracker.Begin(_tracked!);

        // Switch to running state
        _isRunning          = true;
        _cancelRequested    = false;
        _copyCancel.Dispose();
        _copyCancel         = new CancellationTokenSource();
        _processingComplete = false;
        StartBtn.IsEnabled      = false;
        CancelCloseBtn.Content  = "Cancel";
        ShowFilesCheckBox.IsEnabled = false;
        _output.Clear();
        foreach (var note in notes) AppendLog(note);

        // Create a single timestamp folder for this entire run
        _runTimestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        _lastRunLogPaths.Clear();
        ViewLogMenuItem.IsEnabled = false;
        _shortFiles.Clear();
        _moveWorkerTask = null;

        // ── Build per-folder file lists and node map ──────────────────
        // We need to know when every file in a folder is done so we can
        // immediately queue that folder for moving — without waiting for
        // the entire run to finish.
        _folderFiles.Clear();
        _folderFileDone.Clear();
        _joinedParts.Clear();
        _folderNodes.Clear();

        foreach (var file in doneFiles.Concat(filesToProcess))
        {
            if (!_folderFiles.TryGetValue(file.FolderName, out var files))
                _folderFiles[file.FolderName] = files = new List<string>();
            files.Add(file.FileName);
            _folderFileDone[file.FolderName] = 0;
            if (file.IsJoined)
                _joinedParts[Path.Combine(file.FolderName, file.FileName)] = file.SourceFiles;
        }

        // Walk the live tree to populate _folderNodes with TreeItem references.
        BuildFolderNodeMap();
        PrepareRows();
        foreach (var file in doneFiles)
        {
            _folderFileDone[file.FolderName]++;
            SetFileRow(file, RowState.Done, "Done, source file not moved");
        }

        // ── Start the move worker alongside the processing loop ───────
        // The worker runs independently, draining _moveQueue as folders
        // complete. It exits only when _processingComplete is set AND
        // the queue is empty.
        if (!AppSettings.Instance.DisableMoveCompleted)
            _moveWorkerTask = RunMoveWorkerAsync();

        foreach (var folder in _folderFiles.Keys.Where(folder => _folderFileDone[folder] == _folderFiles[folder].Count))
            FinishFolder(folder);

        foreach (var file in filesToProcess)
        {
            if (_cancelRequested) break;

            // Blank line before each file block (except the first) for readability
            if (!_output.IsEmpty)
                AppendLog("");

            AppendLog($"--- Processing: {file.FolderName}\\{file.FileName} ---");
            await ProcessFileAsync(file);

            if (_cancelRequested)
            {
                AppendLog(Volatile.Read(ref _movesPending) > 0
                    ? "Job cancelled. Waiting for folder moves to complete\u2026"
                    : "Job cancelled.");
                break;
            }

            // ── Check if this folder is now fully processed ───────────
            var folder = file.FolderName;
            if (++_folderFileDone[folder] >= _folderFiles[folder].Count)
                FinishFolder(folder);
        }

        if (!_cancelRequested)
            AppendLog("--- Complete ---");

        // Signal the worker that no more folders will arrive, then wait for
        // it to drain whatever is still in the queue before restoring UI.
        _processingComplete = true;

        if (_moveWorkerTask != null)
        {
            CancelCloseBtn.Content   = "Please wait\u2026";
            CancelCloseBtn.IsEnabled = false;
            await _moveWorkerTask;
        }

        // Restore UI state
        _isRunning                  = false;
        _showingResults             = true;
        StartBtn.IsEnabled          = true;
        StartBtn.Content            = "Refresh";
        CancelCloseBtn.Content      = "Close";
        CancelCloseBtn.IsEnabled    = true;
        ShowFilesCheckBox.IsEnabled = !_showFilesLocked;

        AskAboutShortFiles();
        JobTracker.End(_tracked!);
    }

    // ── Folder finished ───────────────────────────────────────────────
    // All the folder's files have run. Queues the good ones to move, unless
    // the user said No to overwriting in Completed\, or Preferences has moves
    // off, for every folder or for one where a file failed.
    private void FinishFolder(string folder)
    {
        var settings = AppSettings.Instance;
        var done     = DoneFiles(folder);
        var problems = _fileStates[folder].Values.Any(state => state > RowState.Left);

        if (done.Count > 0 && _heldFolders.Contains(folder))
        {
            AppendLog($"  Move skipped (files already in Completed): {folder}");
            foreach (var fileName in done)
                SetFileRow(folder, fileName, RowState.Left, "Source file not moved by choice");
        }
        else if (done.Count > 0 && !settings.DisableMoveCompleted &&
                 !(problems && settings.DisableMoveCompletedFiles))
        {
            Interlocked.Increment(ref _movesPending);
            _moveQueue.Enqueue(folder);
            return;   // the move worker colours the folder
        }

        PaintFolderRow(folder);
    }

    // The folder's good files, in the order they ran.
    private List<string> DoneFiles(string folder) =>
        _folderFiles[folder].Where(name => _fileStates[folder].GetValueOrDefault(name, RowState.Failed) == RowState.Done).ToList();

    // ── Build folder node map ─────────────────────────────────────────
    // Walks the live TreeView and populates _folderNodes with the
    // RunFolderNode (which holds a TreeItem reference) for every
    // selectable node — movie folders and TV season folders — keyed on
    // its folder name relative to Input. Each moves, and is coloured, on
    // its own.
    private void BuildFolderNodeMap()
    {
        foreach (TreeViewItem topItem in FolderTree.Items)
        {
            if (topItem.Tag is RunFolderNode movieNode)
            {
                _folderNodes[movieNode.FolderName] = movieNode;
                continue;
            }

            foreach (TreeViewItem seasonItem in topItem.Items)
            {
                if (seasonItem.Tag is RunFolderNode seasonNode)
                    _folderNodes[seasonNode.FolderName] = seasonNode;
            }
        }
    }

    // ── Overwrite prompt ──────────────────────────────────────────────
    // Lists the output files this run would replace and asks once, with
    // Cancel as the default (Andy, 2026-11-29). Continue: they are replaced
    // as each file finishes. Cancel: nothing runs.
    private bool ConfirmOutputOverwrites(List<RunFileNode> filesToProcess)
    {
        _overwriteOutputs.Clear();
        var clashing = filesToProcess
            .SelectMany(f => f.OutputFiles.Select(name => (f.FolderName, FileName: name)))
            .Where(f => File.Exists(OutputPath(f.FolderName, f.FileName)))
            .ToList();
        if (clashing.Count == 0) return true;
        var existing = clashing.Select(f => OutputPath(f.FolderName, f.FileName)).ToList();

        var listed = FileListing.Lines(clashing);

        var heading = existing.Count == 1 ? "1 file already exists." : $"{existing.Count} files already exist.";
        if (!ConfirmDialog.Show(this, $"{heading} Overwrite?\n\n{listed}", "Files Already Exist",
                                "Continue", cancelIsDefault: true))
            return false;

        _overwriteOutputs.UnionWith(existing);
        return true;
    }

    // ── Clash prompt ──────────────────────────────────────────────────
    // Lists the files about to run that already have a file of the same
    // name in Completed\ and asks once whether to overwrite them.
    // Yes: those files replace the ones in Completed\ as their folders move.
    // No:  the run goes ahead; folders holding a clash stay in Input.
    private void AskAboutCompletedClashes(List<RunFileNode> filesToProcess)
    {
        var completedRoot = Path.Combine(_inputDirectory, "Completed");
        var clashes = filesToProcess
            .SelectMany(f => f.SourceFiles.Select(name => Path.Combine(f.FolderName, name)))
            .Where(rel => File.Exists(Path.Combine(completedRoot, rel)))
            .ToList();
        if (clashes.Count == 0) return;

        var listed = FileListing.Lines(clashes.Select(rel => (Path.GetDirectoryName(rel)!, Path.GetFileName(rel))).ToList());

        var answer = MessageBox.Show(this,
            $"These files already exist in Completed:\n\n{listed}\n\n" +
            "Overwrite them?\n\n" +
            "Yes: overwrite them as their folders move.\n" +
            "No: run anyway; the folders holding these files stay in Input.",
            "Files Already in Completed",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

        if (answer == MessageBoxResult.Yes)
            _overwriteFiles.UnionWith(clashes);
        else
            _heldFolders.UnionWith(clashes.Select(rel => Path.GetDirectoryName(rel)!));
    }

    // ── Move worker ───────────────────────────────────────────────────
    // Runs alongside the processing loop. Drains _moveQueue as folders
    // finish. Exits when _processingComplete is true and the queue is empty.
    // Colours the folder amber while it moves, unless it already shows a
    // problem, then by its files.
    //
    // Only the good files that ran move, each into the same place under
    // Completed\ (folders created as needed), so a later disc of a season
    // joins the folder an earlier one left there. A file move on the same
    // drive is a rename. The source folder, and a show folder left with no
    // seasons, are removed once empty.
    private async Task RunMoveWorkerAsync()
    {
        var completedRoot = Path.Combine(_inputDirectory, "Completed");
        // Minimum amber visibility — even an instant move gets a brief
        // flash so the user sees the state change.
        const int AmberMinMs = 300;

        while (!_processingComplete || !_moveQueue.IsEmpty)
        {
            if (_moveQueue.TryDequeue(out var folder))
            {
                var files = DoneFiles(folder);
                if (files.Count == _folderFiles[folder].Count)
                    PaintFolderRow(folder, "MovingRow");

                var sw = Stopwatch.StartNew();
                var (moved, problem) = await Task.Run(() => MoveFolderFiles(folder, files, completedRoot));

                // Hold amber for at least AmberMinMs so it's always visible
                var elapsed = (int)sw.ElapsedMilliseconds;
                if (elapsed < AmberMinMs)
                    await Task.Delay(AmberMinMs - elapsed);

                foreach (var fileName in files.Take(moved))
                    SetFileRow(folder, fileName, RowState.Done, "Done, source file moved");
                if (problem != null)
                    SetFileRow(folder, files[moved], RowState.Failed, $"Source file not moved: {problem}");
                PaintFolderRow(folder);
                Interlocked.Decrement(ref _movesPending);
            }
            else
            {
                // Queue empty but processing still running — yield briefly
                // rather than spinning at 100% CPU.
                await Task.Delay(100);
            }
        }
    }

    // Moves the files into Completed\, a joined title's parts in its place.
    // Stops at the first one that fails; the files already moved stay moved.
    // Returns how many of `files` moved and, if it stopped, what went wrong.
    // Runs on a worker thread.
    private (int Moved, string? Problem) MoveFolderFiles(string folder, List<string> files, string completedRoot)
    {
        var source = Path.Combine(_inputDirectory, folder);
        var dest   = Path.Combine(completedRoot, folder);
        var moved  = 0;

        try
        {
            Directory.CreateDirectory(dest);
            foreach (var fileName in files)
            {
                var title = Path.Combine(folder, fileName);
                foreach (var name in _joinedParts.GetValueOrDefault(title, [fileName]))
                    File.Move(Path.Combine(source, name), Path.Combine(dest, name),
                              overwrite: _overwriteFiles.Contains(Path.Combine(folder, name)));
                moved++;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppendLogFromWorker($"  Error moving {folder} ({moved} of {files.Count} moved): {ex.Message}");
            return (moved, ex.Message);
        }

        AppendLogFromWorker($"  Moved: {folder} ({moved} file{(moved == 1 ? "" : "s")})");
        RemoveEmptyFolders(source, _inputDirectory);
        return (moved, null);
    }

    // Removes a folder once it is empty, then its parents up to (not
    // including) root. Used for a source folder after its files move to
    // Completed\ (a show folder whose last season just moved goes too) and
    // for the staging folders under Processing\ once a file leaves them.
    // A folder that still holds anything stays.
    private void RemoveEmptyFolders(string folderPath, string root)
    {
        var stopAt  = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
        var current = Path.GetFullPath(folderPath).TrimEnd(Path.DirectorySeparatorChar);

        try
        {
            while (!current.Equals(stopAt, StringComparison.OrdinalIgnoreCase) &&
                   !Directory.EnumerateFileSystemEntries(current).Any())
            {
                Directory.Delete(current);
                current = Path.GetDirectoryName(current)!;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppendLogFromWorker($"  Could not remove empty folder {current}: {ex.Message}");
        }
    }

    // For the move worker: its lines go above the running tool's progress.
    private void AppendLogFromWorker(string message) => _output.AddAboveProgress(message);

    // ── Rows after a run ──────────────────────────────────────────────
    // Each file that ran gets a row under its folder, coloured by how it
    // ended, with the details on hover and its log on right-click. The folder
    // takes the colour of its most serious file. All on the UI thread: the
    // run and the move worker both return to it after each await.

    // Readies the rows of the folders about to run. Check marks come off,
    // since a colour takes their place: a mark says an output exists, maybe
    // from an earlier run, a colour says how this run went.
    private void PrepareRows()
    {
        _outputCheckCts?.Cancel();
        _fileStates.Clear();
        _fileItems.Clear();

        foreach (var (folder, files) in _folderFiles)
        {
            _fileStates[folder] = new(StringComparer.OrdinalIgnoreCase);
            if (!_folderNodes.TryGetValue(folder, out var node) || node.TreeItem is not { } folderItem) continue;

            SetFolderCheckmark(folderItem, false);
            foreach (var fileName in files)
            {
                var item = folderItem.Items.OfType<TreeViewItem>()
                    .FirstOrDefault(i => i.Tag is RunFileNode shown && shown.FileName == fileName);
                if (item == null)
                {
                    // Show Files is off, so the file has no row yet.
                    item = new TreeViewItem
                    {
                        Header = new TextBlock { Text = Path.GetFileNameWithoutExtension(fileName), FontSize = 12 }
                    };
                    folderItem.Items.Add(item);
                }
                SetFileCheckmark(item, false);
                _fileItems[Path.Combine(folder, fileName)] = item;
            }
        }
    }

    // Colours a file's row. One that needs attention colours its folder at
    // once, and opens the folder and its show so it can be seen.
    private void SetFileRow(string folder, string fileName, RowState state, string text)
    {
        _fileStates[folder][fileName] = state;
        if (_fileItems.TryGetValue(Path.Combine(folder, fileName), out var item))
        {
            PaintRow(item, $"{state}Row");
            item.ToolTip = text;
            if (_lastRunLogPaths.TryGetValue($"{folder}\\{fileName}", out var logPath))
                item.ContextMenu ??= LogMenu(logPath);
        }

        if (state < RowState.Kept) return;
        PaintFolderRow(folder);
        if (_folderNodes.TryGetValue(folder, out var node) && node.TreeItem is { } folderItem)
        {
            folderItem.IsExpanded = true;
            if (folderItem.Parent is TreeViewItem show) show.IsExpanded = true;
        }
    }

    private void SetFileRow(RunFileNode file, RowState state, string text) =>
        SetFileRow(file.FolderName, file.FileName, state, text);

    private void PaintFolderRow(string folder) =>
        PaintFolderRow(folder, $"{_fileStates[folder].Values.Max()}Row");

    private void PaintFolderRow(string folder, string key)
    {
        if (_folderNodes.TryGetValue(folder, out var node) && node.TreeItem is { } item)
            PaintRow(item, key);
    }

    // key: one of the row brushes in RunRemux.xaml. The text is black on the
    // two yellows, where the dark theme's light text can't be read.
    private void PaintRow(TreeViewItem item, string key)
    {
        item.Background = (Brush)FindResource(key);
        ((FrameworkElement)item.Header).SetValue(TextElement.ForegroundProperty,
            key is "KeptRow" or "MovingRow" ? Brushes.Black : (Brush)FindResource("ForegroundColor"));
    }

    // The right-click menu that opens a file's own log.
    private ContextMenu LogMenu(string logPath)
    {
        var view = new MenuItem { Header = "View Log" };
        view.Click += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo(logPath) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is Win32Exception or IOException)
            {
                MessageDialog.Show(this, $"Could not open the log:\n{logPath}\n\n{ex.Message}", "View Log", DialogIcon.Warning);
            }
        };
        return new ContextMenu { Items = { view } };
    }

    // ── Short files ───────────────────────────────────────────────────
    // Asks about each transcode that came out short, once the run is over so
    // a batch left running never waits on an answer (Andy, 2026-12-17). Keep
    // puts it in Output; Delete, the default, removes it. The source stays in
    // Input either way. With the window closed there is no one to ask: the
    // files stay in Processing\, where running them again replaces them.
    private void AskAboutShortFiles()
    {
        if (_closed) return;

        foreach (var shortFile in _shortFiles)
        {
            var file      = shortFile.File;
            var stagePath = StagingPath(file);
            var finalPath = FinalOutputPath(file);

            var replaces = File.Exists(finalPath) ? ", replacing the file already there" : "";
            var keep = ConfirmDialog.Show(this,
                $"{FileListing.DisplayName(file.FolderName, file.FileName)}\n\n" +
                $"Only {shortFile.Written:N0} of {shortFile.Expected:N0} frames were written, so part of the picture is missing.\n\n" +
                $"Keep: put it in Output{replaces}.\n" +
                "Delete: remove it.\n\n" +
                "The source stays in Input either way.",
                "Short File", "Keep", cancelIsDefault: true, cancelLabel: "Delete");

            if (!keep)
            {
                DeleteStaged(stagePath, AppendLog);
                AppendLog($"  Short file deleted: {file.FolderName}\\{file.FileName}");
                SetFileRow(file, RowState.Failed, $"Deleted, {shortFile.Count}");
            }
            else if (PlaceOutput(stagePath, finalPath, AppendLog, out _))
            {
                AppendLog($"  Short file kept: {finalPath}");
                SetFileRow(file, RowState.Kept, $"Only {shortFile.Count}");
            }
            else
            {
                SetFileRow(file, RowState.Failed, "Could not be put in Output, see the output");
            }

            var stageFolder = Path.GetDirectoryName(stagePath)!;
            if (Directory.Exists(stageFolder))
                RemoveEmptyFolders(stageFolder, _outputDirectory);
        }
    }

    // ── Cancel / Close button ─────────────────────────────────────────
    private void CancelCloseBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_isRunning)
        {
            // Cancel — kill the running process and disable the button.
            // StartBtn_Click will re-enable it as "Close" once the move
            // worker has drained the queue.
            _cancelRequested         = true;
            _copyCancel.Cancel();
            CancelCloseBtn.Content   = "Please wait\u2026";
            CancelCloseBtn.IsEnabled = false;
            // Only this run's own process (and anything it started) is
            // killed. Killing by name also stopped every other mkvmerge,
            // or ffmpeg on the PC, Rip mode's chapter check included.
            try
            {
                _currentProcess?.Kill(entireProcessTree: true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
            {
                // It ended (or was cleaned up) between the check and the kill.
            }
        }
        else
        {
            Close();
        }
    }

    // ── Process a single file ─────────────────────────────────────────
    // A file with a settings record runs the command built from it. With
    // no record, Remux copies the file as it is (FileCopy), or joins or splits
    // a title with every track kept; Transcode runs a command built from
    // defaults (not saved).
    //
    // Every file is written to <Output>\Processing\<folder>\ and moved to
    // <Output>\<folder>\ only when it finishes cleanly, so a cancelled or
    // failed file never leaves a partial file behind or touches the file
    // already there (Andy, 2026-11-29). The command is built from the
    // file's settings record for this run's folders (FileSettings).
    private async Task ProcessFileAsync(RunFileNode file)
    {
        var nameNoExt    = Path.GetFileNameWithoutExtension(file.FileName);
        var settingsFile = FileSettings.PathFor(_inputDirectory, _isTranscodeMode, file.FolderName, file.FileName);

        var settings             = AppSettings.Instance;
        var writeLog             = settings.WriteLogFiles;
        var ffmpegVerboseLogging = writeLog && settings.FfmpegVerboseLogging;
        var mkvMergeVerbose      = writeLog && settings.MkvMergeVerbose;

        var finalPath = FinalOutputPath(file);
        var stagePath = StagingPath(file);

        // ── Prepare log file if enabled ───────────────────────────────
        TextWriter? logWriter = null;
        _currentLogPath = null;

        if (writeLog)
        {
            try
            {
                var logDir = Path.Combine(_outputDirectory, "Logs", _runTimestamp,
                                          file.FolderName);
                Directory.CreateDirectory(logDir);
                var logFileName = nameNoExt + ".log";
                var logPath     = Path.Combine(logDir, logFileName);
                _currentLogPath = logPath;
                _lastRunLogPaths[$"{file.FolderName}\\{file.FileName}"] = logPath;

                // The tool's two output streams are read on threads of their own.
                logWriter = TextWriter.Synchronized(
                    new StreamWriter(logPath, append: false, System.Text.Encoding.UTF8));
                logWriter.WriteLine($"TranscodeTools Log");
                logWriter.WriteLine($"Run:  {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                logWriter.WriteLine($"File: {file.FolderName}\\{file.FileName}");
                logWriter.WriteLine(new string('-', 60));
                logWriter.WriteLine();
            }
            catch (Exception ex)
            {
                AppendLog($"  Warning: could not create log file: {ex.Message}");
                logWriter = null;
            }
        }

        // Writes to both the Run window and the log file.
        void LogLine(string message)
        {
            AppendLog(message);
            logWriter?.WriteLine(message);
        }

        // Says what is done with the file, such as the command run, then
        // where it will end up.
        void LogStart(string what)
        {
            LogLine(what);
            LogLine($"Output:  {(file.IsSplit ? Path.GetDirectoryName(finalPath) : finalPath)}");
            LogLine("");
        }

        var succeeded         = false;
        var keepStaged        = false;
        var joinedWithWarning = false;
        var madeFiles         = new List<string>();
        var joinOptions       = "";
        _failure              = writeLog ? "Failed, see the log" : "Failed, see the output";
        JobTracker.Set(_tracked!, TrackedName(file), TrackedStatus.Running, FilesWritten(file, stagePath));

        try
        {
            if (!StagedFiles(file, stagePath).All(path => PrepareStaging(path, LogLine))) return;

            var inputFiles = file.SourceFiles
                .Select(name => Path.Combine(_inputDirectory, file.FolderName, name)).ToList();
            if (file.IsJoined)
            {
                if (await PrepareJoinAsync(inputFiles, stagePath, madeFiles, LogLine, logWriter) is not { } options) return;
                joinOptions = options;
            }

            if (_isTranscodeMode || File.Exists(settingsFile) || file.IsJoined || file.IsSplit)
            {
                if (await BuildCommandAsync(file, settingsFile, inputFiles, stagePath, joinOptions,
                                            ffmpegVerboseLogging, mkvMergeVerbose, LogLine) is not { } run)
                    return;

                LogStart($"Command: {run.Command}");
                if (_isTranscodeMode)
                    await LogTranscodeSummaryAsync(run.Command, run.BitDepth, logWriter);

                var (exe, args) = CommandBuilder.SplitCommand(run.Command);
                var (exitCode, framesWritten) = await RunProcessAsync(exe, args, logWriter: logWriter,
                                   verboseLogging: _isTranscodeMode && ffmpegVerboseLogging);

                // mkvmerge exits 1 when it finished with warnings: the file is
                // written and usable, so it counts as done (Andy, 2026-11-29).
                // 2 is an error.
                var mkvMergeWarnings = !_isTranscodeMode && exitCode == MkvMergeWarningsExitCode;
                if (mkvMergeWarnings)
                    LogLine("  mkvmerge finished with warnings (see above).");
                joinedWithWarning = mkvMergeWarnings && file.IsJoined;
                succeeded = exitCode == 0 || mkvMergeWarnings;

                // ffmpeg ends with 0 even when a damaged file lost most of
                // its frames, or all of them (measured 2026-12-16).
                if (succeeded && _isTranscodeMode && !_testMode)
                    succeeded = IsWhole(file, run, framesWritten, LogLine, out keepStaged);
            }
            else
            {
                // Remux, no settings record.
                succeeded = await CopyFileAsync(inputFiles[0], stagePath, LogStart, LogLine);
            }

            if (succeeded && file.IsSplit)
                (succeeded, keepStaged) = await PlaceNewFilesAsync(file, stagePath, LogLine, logWriter);
            else if (succeeded)
                succeeded = PlaceOutput(stagePath, finalPath, LogLine, out keepStaged);
        }
        finally
        {
            if (succeeded && joinedWithWarning)
            {
                // Its parts stay in Input until the user has checked it.
                SetFileRow(file, RowState.Kept, "Joined with a warning, check that it plays. Source files not moved");
            }
            else if (succeeded)
            {
                SetFileRow(file, RowState.Done, "Done, source file not moved");
            }
            else
            {
                if (!_cancelRequested)
                    SetFileRow(file, RowState.Failed, _failure);
                if (!keepStaged)
                    foreach (var staged in StagedFiles(file, stagePath))
                        DeleteStaged(staged, LogLine);
            }
            foreach (var made in madeFiles)
                DeleteStaged(made, LogLine);
            // One kept in Processing\ isn't settled: it runs again if the app
            // closes before the user has been asked.
            if (succeeded || !keepStaged)
                JobTracker.Set(_tracked!, TrackedName(file), succeeded ? TrackedStatus.Done : TrackedStatus.Failed);
            var stageFolder = Path.GetDirectoryName(stagePath)!;
            if (Directory.Exists(stageFolder))
                RemoveEmptyFolders(stageFolder, _outputDirectory);

            if (logWriter != null)
            {
                logWriter.WriteLine();
                logWriter.WriteLine(new string('-', 60));
                logWriter.WriteLine($"Completed: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                logWriter.Dispose();
            }

            // Enable View Log if we wrote any log files this run
            if (writeLog && !string.IsNullOrEmpty(_runTimestamp))
                ViewLogMenuItem.IsEnabled = true;
        }
    }

    // ── Frame check ───────────────────────────────────────────────────
    // Whether a finished transcode has the whole film. More than a second of
    // frames missing makes it short: it stays in Processing\ to be asked about
    // when the run ends. None at all is a failure. The good files compared
    // missed by 2 frames at most (2026-12-17).
    private bool IsWhole(RunFileNode file, RunCommand run, long? written, Action<string> log,
                         out bool keepStaged)
    {
        keepStaged = false;
        if (written == 0)
        {
            log("  Failed: no frames were written.");
            _failure = "Failed, no frames written";
            return false;
        }
        if (written is not { } frames)
        {
            log("  Frames not checked: ffmpeg didn't say how many it wrote.");
            return true;
        }
        if (run.ExpectedFrames is not { } expected)
        {
            log("  Frames not checked: the source doesn't say how many it has.");
            return true;
        }

        var oneSecond = expected / Math.Max(run.SourceSeconds, 1);
        if (expected - frames <= oneSecond) return true;

        var shortFile = new ShortFile(file, frames, expected);
        _shortFiles.Add(shortFile);
        log($"  Short: only {shortFile.Count}. Kept in {StagingFolderName}\\ until the run ends.");
        _failure   = "Short, waiting for the batch run to complete";
        keepStaged = true;
        return false;
    }

    // ── Before a join ─────────────────────────────────────────────────
    // What a joined title's parts need first (JoinCheck):
    //   - Different frame rates: the option that tags the joined file, for
    //     Transcode to keep them. Returned, or "" for none.
    //   - Different video setup data: each part has to carry it in the video
    //     itself or the picture breaks at the join. A part that doesn't is
    //     copied into the staging folder with it added, and the copy takes
    //     its place in inputFiles.
    // Files written for this are listed in madeFiles for the caller to
    // delete. Null when something failed, logged.
    private async Task<string?> PrepareJoinAsync(List<string> inputFiles, string stagePath, List<string> madeFiles,
                                                 Action<string> log, TextWriter? logWriter)
    {
        try
        {
            var parts = new List<List<JoinTrack>>();
            foreach (var path in inputFiles)
                parts.Add(await FfprobeService.ProbeJoinTracksAsync(path));

            var tagOption = "";
            if (JoinCheck.RatesTagXml(parts) is { } tag)
            {
                var tagFile = TagFile(stagePath);
                madeFiles.Add(tagFile);
                await File.WriteAllTextAsync(tagFile, tag);
                tagOption = $" --global-tags \"{tagFile}\"";
                log("  The parts have different frame rates. Tagging the file so Transcode keeps them.");
            }
            if (!JoinCheck.SetupDiffers(parts)) return tagOption;

            for (var i = 0; i < parts.Count; i++)
            {
                if (JoinCheck.VideoOf(parts[i]) is not { } video ||
                    JoinCheck.CarriesSetup(video, await FfprobeService.ProbeFirstVideoPacketAsync(inputFiles[i]))) continue;

                if (string.IsNullOrWhiteSpace(AppSettings.Instance.FFmpeg_Path))
                {
                    log("  Joining these files needs ffmpeg. Set its path in Preferences.");
                    _failure = "Needs ffmpeg, set its path in Preferences";
                    return null;
                }

                var copy = PartCopy(stagePath, i);
                madeFiles.Add(copy);
                log($"  Adding the video setup data to part {i + 1}, so it plays after the join.");
                var (exe, args) = CommandBuilder.SplitCommand(JoinCheck.AddSetupCommand(video, inputFiles[i], copy));
                log($"Command: \"{exe}\" {args}");
                var (exitCode, _) = await RunProcessAsync(exe, args, logWriter: logWriter);
                if (exitCode != 0) return null;
                inputFiles[i] = copy;
            }
            return tagOption;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"  Could not write to {StagingFolderName}\\: {ex.Message}");
            _failure = "Could not write to the Output folder";
            return null;
        }
        catch (Exception ex)
        {
            // FfprobeService reports a failed probe as a plain Exception.
            log($"  Could not read a part's tracks: {ex.Message}");
            _failure = "A part could not be read";
            return null;
        }
    }

    // ── Command from the settings record ──────────────────────────────
    // Builds the file's command from its settings record (or, for
    // Transcode with no record, from defaults), writing to stagePath. The
    // file is probed first so the record can be checked against its
    // tracks. A record saved for the other GPU, one that can't be read,
    // or one naming tracks the file doesn't have stops the file, logged.
    // Returns null when the file can't run. inputFiles is one file, or a
    // joined title's parts, whose tracks are the first one's; extraOptions
    // is what PrepareJoinAsync returned for them.
    private async Task<RunCommand?> BuildCommandAsync(RunFileNode file, string settingsFile,
        IReadOnlyList<string> inputFiles, string stagePath, string extraOptions,
        bool ffmpegVerbose, bool mkvMergeVerbose, Action<string> log)
    {
        FfprobeService.ProbeResult probe;
        try
        {
            probe = await FfprobeService.ProbeFileAsync(inputFiles[0]);
            if (file.IsJoined)
                extraOptions += await JoinCuts.SplitOptionAsync(
                    file.Parts.Zip(inputFiles, (part, path) => new JoinInput(path, part.Start, part.End)).ToList());
            if (file.IsSplit && !File.Exists(CommandBuilder.MkvPropEditPath))
            {
                log($"  Splitting needs mkvpropedit, which comes with mkvmerge. It isn't at {CommandBuilder.MkvPropEditPath}.");
                _failure = "Needs mkvpropedit, see the output";
                return null;
            }
            if (file.IsSplit)
                extraOptions += await SplitTitles.SplitOptionAsync(inputFiles[0], file.Title.NewFiles);
        }
        catch (Exception ex)
        {
            // FfprobeService reports a failed probe as a plain Exception.
            log($"  Could not read the file's tracks: {ex.Message}");
            _failure = "The file could not be read";
            return null;
        }

        try
        {
            if (_isTranscodeMode)
            {
                var video     = new ObservableCollection<TranscodeVideoTrack>(probe.TranscodeVideo);
                var audio     = new ObservableCollection<TranscodeAudioTrack>(probe.TranscodeAudio);
                var subtitles = new ObservableCollection<TranscodeSubtitleTrack>(probe.TranscodeSubtitle);

                string? qualityFlags = null;
                if (FileSettings.Read<TranscodeSettings>(settingsFile) is { } record)
                {
                    if (FileSettings.VendorProblem(record) is { } vendor)
                    {
                        log($"  {vendor}");
                        return null;
                    }
                    if (HasMissingTracks(FileSettings.ApplyTranscode(record, video.FirstOrDefault(), audio, subtitles), log))
                        return null;
                    qualityFlags = record.QualityFlags;
                }
                else
                {
                    log("  (No settings file found — running from defaults)");
                }

                var command = CommandBuilder.BuildTranscodeCommand(
                    stagePath, inputFiles[0], video, audio, subtitles, ffmpegVerbose, qualityFlags);
                var track   = video.FirstOrDefault();
                if (_testMode) return new RunCommand(ApplyTestMode(command), BitDepth: track?.BitDepth ?? "");

                return track != null
                    ? new RunCommand(command, CommandBuilder.ExpectedFrames(track), track.SourceSeconds, track.BitDepth)
                    : new RunCommand(command);
            }

            if (FileSettings.Read<RemuxSettings>(settingsFile) is not { } remux)
            {
                if (file.IsJoined || file.IsSplit)
                {
                    log("  (No settings file found, so every track is kept)");
                    var keepAll = CommandBuilder.BuildKeepAllCommand(stagePath, inputFiles, extraOptions);
                    return new RunCommand(mkvMergeVerbose ? InjectMkvMergeVerbose(keepAll) : keepAll);
                }
                log($"  The settings file is no longer there: {settingsFile}");
                return null;
            }

            var remuxAudio     = new ObservableCollection<RemuxAudioTrack>(probe.RemuxAudio);
            var remuxSubtitles = new ObservableCollection<RemuxSubtitleTrack>(probe.RemuxSubtitle);
            if (HasMissingTracks(FileSettings.ApplyRemux(remux, remuxAudio, remuxSubtitles), log))
                return null;

            var remuxCommand = CommandBuilder.BuildRemuxCommand(stagePath, inputFiles, remuxAudio, remuxSubtitles, extraOptions);
            return new RunCommand(mkvMergeVerbose ? InjectMkvMergeVerbose(remuxCommand) : remuxCommand);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            log($"  The settings file could not be read: {ex.Message}");
            return null;
        }
        catch (InvalidOperationException ex)
        {
            // CommandBuilder's own checks, e.g. no audio track kept.
            log($"  {ex.Message}");
            return null;
        }
    }

    // Logs the record's tracks the file doesn't have; true when there are any.
    private static bool HasMissingTracks(List<string> missing, Action<string> log)
    {
        if (missing.Count == 0) return false;
        log($"  The saved settings name tracks this file doesn't have: {string.Join(", ", missing)}. " +
            "Save the settings again to run it.");
        return true;
    }

    // ── Output paths ──────────────────────────────────────────────────
    // A file's finished path: <Output>\<folder>\<file>, the same name as
    // the source. Test mode adds its [test-nvenc] / [test-qsv] moniker.
    private string FinalOutputPath(RunFileNode file) => OutputPath(file.FolderName, file.FileName);

    private string OutputPath(string folder, string fileName)
    {
        var path = Path.Combine(_outputDirectory, folder, fileName);
        return _testMode ? TestModePath(path) : path;
    }

    // Where the file is written while it runs:
    // <Output>\Processing\<folder>\<file>, under its finished name. The new
    // files of a split title get theirs once they are written (StagedFiles).
    private string StagingPath(RunFileNode file) =>
        Path.Combine(_outputDirectory, StagingFolderName, file.FolderName,
                     file.IsSplit ? "split.mkv" : Path.GetFileName(FinalOutputPath(file)));

    // The files a run of this one leaves in the staging folder, in order.
    // mkvmerge writes a split's as split-001.mkv, split-002.mkv, or as
    // split.mkv when there is only one. Its own numbering is used: told where
    // to put the number (%03d), it crashes on a folder name with a Plex tag in
    // braces (measured 2026-12-28, mkvmerge 82).
    private static List<string> StagedFiles(RunFileNode file, string stagePath) =>
        file.OutputFiles.Count == 1
            ? [stagePath]
            : file.OutputFiles.Select((_, i) => Path.ChangeExtension(stagePath, null) + $"-{i + 1:000}.mkv").ToList();

    // Everything a run of this one can write in the staging folder: the files
    // above and, for a joined title, what PrepareJoinAsync makes.
    private static List<string> FilesWritten(RunFileNode file, string stagePath) =>
        file.IsJoined
            ? [stagePath, TagFile(stagePath), .. file.SourceFiles.Select((_, i) => PartCopy(stagePath, i))]
            : StagedFiles(file, stagePath);

    private static string TagFile(string stagePath) => Path.ChangeExtension(stagePath, ".tags.xml");
    private static string PartCopy(string stagePath, int part) => Path.ChangeExtension(stagePath, $".part{part + 1}.mkv");

    // Creates the staging folder and clears anything a crashed run left
    // at the staging path, so the one file there is this run's.
    private static bool PrepareStaging(string stagePath, Action<string> log)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(stagePath)!);
            File.Delete(stagePath);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"  Could not prepare {stagePath}: {ex.Message}");
            return false;
        }
    }

    // Moves a finished file from the staging folder into place. It
    // replaces a file already there only when the user chose Continue for
    // it at Start; one that appeared during the run is left alone and the
    // finished file stays in the staging folder, so nothing is lost.
    private bool PlaceOutput(string stagePath, string finalPath, Action<string> log, out bool keepStaged)
    {
        keepStaged = false;
        if (!File.Exists(stagePath))
        {
            log($"  Nothing was written to {stagePath}.");
            return false;
        }

        var overwrite = _overwriteOutputs.Contains(finalPath);
        if (!overwrite && File.Exists(finalPath))
        {
            keepStaged = true;
            log($"  Not moved: {finalPath} appeared during the run. The finished file was kept as {stagePath}.");
            return false;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(finalPath)!);
            File.Move(stagePath, finalPath, overwrite);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            keepStaged = true;
            log($"  Not moved to {finalPath}: {ex.Message} The finished file was kept as {stagePath}.");
            return false;
        }
    }

    // Gives a split title's new files their titles, then puts them in place
    // under their own names. All or none are started on: a file missing from
    // what mkvmerge wrote fails the split before any is placed. KeepStaged: one
    // could not be placed, so what is still in the staging folder is kept.
    private async Task<(bool Succeeded, bool KeepStaged)> PlaceNewFilesAsync(
        RunFileNode file, string stagePath, Action<string> log, TextWriter? logWriter)
    {
        var staged  = StagedFiles(file, stagePath);
        var written = staged.Count(File.Exists);
        if (written < staged.Count)
        {
            log($"  Only {written} of {staged.Count} new files were written.");
            return (false, false);
        }

        foreach (var (path, name) in staged.Zip(file.OutputFiles))
        {
            var (exe, args) = CommandBuilder.SplitCommand(CommandBuilder.BuildTitleCommand(path, name));
            var (exitCode, _) = await RunProcessAsync(exe, args, logWriter: logWriter);
            if (exitCode is not (0 or MkvMergeWarningsExitCode))
            {
                log($"  Could not write the title into {name}.");
                return (false, false);
            }
        }

        foreach (var (path, name) in staged.Zip(file.OutputFiles))
        {
            var finalPath = OutputPath(file.FolderName, name);
            if (!PlaceOutput(path, finalPath, log, out var keepStaged)) return (false, keepStaged);
            log($"  New file: {finalPath}");
        }
        return (true, false);
    }

    // Deletes a cancelled or failed file's partial output.
    private static void DeleteStaged(string stagePath, Action<string> log)
    {
        try
        {
            File.Delete(stagePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"  Could not remove the partial file {stagePath}: {ex.Message}");
        }
    }

    // Injects "-v " right after the quoted mkvmerge executable path so
    // mkvmerge runs at verbosity level 2 (default is 1). Called at
    // runtime only; the file on disk stores the non-verbose form.
    //
    // Expected command shape: "X:\...\mkvmerge.exe" --output "..." ...
    // We find the closing quote of the exe path and insert " -v"
    // immediately after it. If the command doesn't start with a quote
    // (which shouldn't happen for mkvmerge), we no-op to stay safe.
    private static string InjectMkvMergeVerbose(string command)
    {
        if (!command.StartsWith("\"")) return command;
        var endQuote = command.IndexOf('"', 1);
        if (endQuote < 0) return command;
        return command.Substring(0, endQuote + 1) + " -v" + command.Substring(endQuote + 1);
    }

    // Modifies a transcode command for test mode: injects
    // -ss 00:10:00 -t 00:05:00 as output options (after the input path),
    // so ffmpeg encodes 5 minutes starting at the 10-minute mark.
    // Output-side seek works with hardware decoders (QSV/CUDA), which
    // cannot perform random-access input-side seeks. The output file's
    // [test-<method>] moniker is set by FinalOutputPath (TestModePath).
    private static string ApplyTestMode(string command)
    {
        var iIdx = command.IndexOf(" -i \"", StringComparison.Ordinal);
        if (iIdx >= 0)
        {
            var inputQuoteStart = command.IndexOf('"', iIdx + 4);
            var inputQuoteEnd   = command.IndexOf('"', inputQuoteStart + 1);
            if (inputQuoteEnd >= 0)
                command = command.Insert(inputQuoteEnd + 1, " -ss 00:10:00 -t 00:05:00");
        }
        return command;
    }

    // Adds the [test-<method>] moniker to a test mode output so test clips
    // are clearly identifiable alongside real encodes in the output folder.
    //     e.g.  Beetlejuice (1998)-480p.mkv
    //       →   Beetlejuice (1998)-480p [test-qsv].mkv
    private static string TestModePath(string path)
    {
        var methodTag = AppSettings.Instance.GpuVendor.Equals("Intel", StringComparison.OrdinalIgnoreCase)
            ? "test-qsv" : "test-nvenc";
        return Path.Combine(Path.GetDirectoryName(path) ?? "",
            $"{Path.GetFileNameWithoutExtension(path)} [{methodTag}]{Path.GetExtension(path)}");
    }

    // ── Transcode summary logger ──────────────────────────────────────
    // Runs ffprobe on the input file and writes a per-track summary to
    // the log before ffmpeg starts. Cross-references the saved command
    // to show what is done with each track: copied, encoded or burned in.
    //
    // Example output:
    //   Input:    Casino Royale (2006).mkv
    //   Video:    0, h264 → hevc_nvenc, 1920x1080, 24000/1001fps, 8-bit → 10-bit, preset p5
    //   Audio:    1, DTS 5.1 768k → copy
    //   Audio:    2, DTS-HD MA 5.1 → copy
    //   Audio:    3, AC3 stereo 224k → copy
    //   Subtitle: 4, PGS → burned in
    //   Subtitle: 5, PGS → copy
    private async Task LogTranscodeSummaryAsync(string command, string outputDepth, TextWriter? logWriter = null)
    {
        try
        {
            // Local helper — writes to both the Run window and the log file.
            void LogLine(string msg) { AppendLog(msg); logWriter?.WriteLine(msg); }
            // ── Extract input and output paths from command ────────────
            // Input path follows -i, output path is the last quoted token.
            var inputPath  = ExtractQuotedArg(command, "-i");

            if (string.IsNullOrWhiteSpace(inputPath)) return;

            // ── Probe the input file ──────────────────────────────────
            var probe = await FfprobeService.ProbeFileAsync(inputPath);

            LogLine($"Input:    {Path.GetFileName(inputPath)}");
            if (!string.IsNullOrWhiteSpace(probe.Duration))
                LogLine($"Runtime:  {probe.Duration}");

            // ── Parse command decisions ───────────────────────────────
            // Read encode codec (after -i) and preset.
            var tokens = command.Split(' ');

            // Video encode codec: find -c:v after -i
            var encodeCodec = "hevc_nvenc";
            var preset      = AppSettings.Instance.DefaultPreset;
            var inputIndex  = Array.IndexOf(tokens, "-i");
            if (inputIndex >= 0)
            {
                for (int i = inputIndex + 1; i < tokens.Length - 1; i++)
                {
                    if (tokens[i] == "-c:v") { encodeCodec = tokens[i + 1]; break; }
                }
            }
            var presetIndex = Array.IndexOf(tokens, "-preset");
            if (presetIndex >= 0 && presetIndex + 1 < tokens.Length)
                preset = tokens[presetIndex + 1];

            // ── Video summary ─────────────────────────────────────────
            var video = probe.RemuxVideo.FirstOrDefault();
            if (video != null)
            {
                // An arrow marks each thing the transcode changes (Andy,
                // 2026-12-29). A copied track (Dolby Vision) has no preset.
                var isCopy = encodeCodec == "copy";
                var depth  = isCopy || video.BitDepth == outputDepth ? video.BitDepth
                           : video.BitDepth.Length == 0              ? outputDepth
                           :                                           $"{video.BitDepth} → {outputDepth}";
                LogLine($"Video:    {video.OriginalTrackIndex}, {video.VideoFormat} → {encodeCodec}, " +
                        $"{video.Resolution}, {video.Fps}fps" +
                        (depth.Length > 0 ? $", {depth}" : "") +
                        (isCopy ? "" : $", preset {preset}"));
            }

            // ── Audio summary — one line per track written ────────────
            // Only what the run does; tracks left out aren't listed (Andy,
            // 2026-12-29). A lossy track derived from a lossless one names
            // the same source track.
            foreach (Match map in AudioMap.Matches(command))
            {
                var t       = probe.RemuxAudio[int.Parse(map.Groups["source"].Value)];
                var codec   = string.IsNullOrWhiteSpace(t.AudioFormat) ? "?" : t.AudioFormat;
                var width   = string.IsNullOrWhiteSpace(t.Width)       ? "" : $" {t.Width}";
                var srcBr   = string.IsNullOrWhiteSpace(t.BitRate)     ? "" : $" {t.BitRate}k";
                var bitRate = map.Groups["bitrate"].Success ? $" {map.Groups["bitrate"].Value}" : "";

                LogLine($"Audio:    {t.OriginalTrackIndex}, {codec}{width}{srcBr} → {map.Groups["codec"].Value}{bitRate}");
            }

            // ── Subtitle summary — copied and burned tracks ───────────
            foreach (Match map in SubtitleMap.Matches(command).OrderBy(m => int.Parse(m.Groups["source"].Value)))
            {
                var t     = probe.RemuxSubtitle[int.Parse(map.Groups["source"].Value)];
                var codec = string.IsNullOrWhiteSpace(t.SubtitleFormat) ? "?" : t.SubtitleFormat;
                LogLine($"Subtitle: {t.OriginalTrackIndex}, {codec} → {(map.Groups["burned"].Success ? "burned in" : "copy")}");
            }

            LogLine("");  // blank line before progress output
        }
        catch
        {
            // If probing fails for any reason, skip the summary and
            // proceed with the encode — don't block processing.
        }
    }

    // The tracks a transcode command writes or burns in. Sources are
    // numbered among the file's audio or subtitle tracks.
    private static readonly Regex AudioMap = new(
        @" -map 0:a:(?<source>\d+) -c:a:\d+ (?<codec>\S+)(?: -b:a:\d+ (?<bitrate>\S+))?", RegexOptions.Compiled);
    private static readonly Regex SubtitleMap = new(
        @"(?<burned>\[)0:s:(?<source>\d+)\]| -map 0:s:(?<source>\d+) ", RegexOptions.Compiled);

    // Extracts the quoted argument that follows a named flag in a command string.
    // e.g. ExtractQuotedArg(command, "-i") returns the path after -i.
    private static string ExtractQuotedArg(string command, string flag)
    {
        var flagIndex = command.IndexOf(flag + " \"", StringComparison.OrdinalIgnoreCase);
        if (flagIndex < 0) return "";

        var start = command.IndexOf('"', flagIndex + flag.Length);
        if (start < 0) return "";

        var end = command.IndexOf('"', start + 1);
        if (end < 0) return "";

        return command.Substring(start + 1, end - start - 1);
    }

    // ── Copy a file as it is ──────────────────────────────────────────
    // Returns false when it failed, logged, or was cancelled. The caller
    // deletes what was written.
    private async Task<bool> CopyFileAsync(string source, string stagePath, Action<string> logStart, Action<string> log)
    {
        logStart($"Copying: {source} (no saved settings)");
        try
        {
            var bytes = await FileCopy.CopyAsync(source, stagePath,
                percent => _output.SetProgress($"Progress: {percent}%"), _copyCancel.Token);
            if (bytes is not { } copied) return false;   // the run says it was cancelled
            log($"Copied {ManagedFiles.SizeText(copied)}.");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"  Not copied: {ex.Message}");
            return false;
        }
    }

    // ── Run an external process and stream output to the log ──────────
    // Uses async/await so the UI stays responsive throughout. The tool's
    // lines are taken as they are read, on background threads: to the log
    // file, and to the window's output unless verbose logging is on.
    // Returns the exit code, and the frames written by ffmpeg's last progress
    // line (null for the other tools).
    //
    // workingDirectory is optional — only needed for Transcode mode,
    // where other-transcode writes its output .mkv to the current
    // working directory rather than using an explicit --output flag.
    private async Task<(int ExitCode, long? FramesWritten)> RunProcessAsync(string exe, string args,
                                            string? workingDirectory = null,
                                            TextWriter? logWriter = null,
                                            bool verboseLogging = false)
    {
        int   exitCode      = -1;
        long? framesWritten = null;
        var psi = new ProcessStartInfo
        {
            FileName               = exe,
            Arguments              = args,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };

        if (!string.IsNullOrWhiteSpace(workingDirectory))
            psi.WorkingDirectory = workingDirectory;

        _currentProcess = new Process { StartInfo = psi };

        // ── Verbose mode: animated text ticker ───────────────────────
        // Since all ffmpeg output goes to the log file, the window shows
        // an animated [----      ] ticker so the user knows work is ongoing.
        // A CancellationTokenSource lets us stop the ticker when the
        // process finishes.
        CancellationTokenSource? tickerCts = null;
        Task? tickerTask = null;

        if (verboseLogging)
        {
            tickerCts  = new CancellationTokenSource();
            tickerTask = RunTickerAsync(tickerCts.Token);
        }

        void OnLine(object sender, DataReceivedEventArgs e)
        {
            if (e.Data == null) return;
            if (FrameCount.Match(e.Data) is { Success: true } count)
                framesWritten = long.Parse(count.Groups[1].Value);

            if (verboseLogging)
            {
                logWriter?.WriteLine(e.Data);
                return;
            }

            // Tools pad their lines to overwrite each other on a console.
            var line = e.Data.Trim();

            // Progress stays out of the log file: hundreds of near-identical lines.
            if (IsProgressLine(line))
            {
                _output.SetProgress(line);
                return;
            }
            if (line.Length > 0) _output.Add(line);
            logWriter?.WriteLine(e.Data);
        }
        _currentProcess.OutputDataReceived += OnLine;
        _currentProcess.ErrorDataReceived  += OnLine;

        try
        {
            _currentProcess.Start();
            using var held = ProcessJob.Hold(_currentProcess, Path.GetFileNameWithoutExtension(exe), AppendLog);
            _currentProcess.BeginOutputReadLine();
            _currentProcess.BeginErrorReadLine();

            await _currentProcess.WaitForExitAsync();
            exitCode = _currentProcess.ExitCode;
        }
        catch (Exception ex)
        {
            AppendLog($"Error running process: {ex.Message}");
            logWriter?.WriteLine($"Error running process: {ex.Message}");
        }
        finally
        {
            _currentProcess.Dispose();
            _currentProcess = null;

            if (tickerCts != null)
            {
                tickerCts.Cancel();
                try { await tickerTask!; } catch { }
                tickerCts.Dispose();
                _output.SetProgress(null);
            }
        }

        return (exitCode, framesWritten);
    }

    // The count in ffmpeg's progress line: "frame= 1234 fps=...".
    private static readonly Regex FrameCount = new(@"^\s*frame=\s*(\d+)", RegexOptions.Compiled);

    // ── Animated text ticker ──────────────────────────────────────────
    // Writes a bouncing [----      ] indicator to the output log while
    // verbose-mode ffmpeg runs, as its progress line.
    private const int TickerWidth = 12;

    private async Task RunTickerAsync(CancellationToken ct)
    {
        int  pos       = 0;
        int  direction = 1;
        const int blockLen = 4;

        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(120, ct).ContinueWith(_ => { });  // swallow cancellation

            if (ct.IsCancellationRequested) break;

            var bar = new char[TickerWidth];
            for (int i = 0; i < TickerWidth; i++)
                bar[i] = (i >= pos && i < pos + blockLen) ? '-' : ' ';
            _output.SetProgress($"Processing... [{new string(bar)}]  Details in log file");

            pos += direction;
            if (pos + blockLen >= TickerWidth) direction = -1;
            if (pos <= 0)                      direction =  1;
        }
    }

    // True for a progress line: each replaces the last in the window, and
    // none goes to the plain log file.
    private static bool IsProgressLine(string display) =>
        display.StartsWith("frame=",    StringComparison.OrdinalIgnoreCase) ||
        display.StartsWith("Progress:", StringComparison.OrdinalIgnoreCase);

    // Adds a status message, such as "--- Processing ---", to the output.
    private void AppendLog(string message) => _output.Add(message);

    // ── Build the list of files to process ───────────────────────────
    // In folders-only mode: all .mkv files in checked folders.
    // In show-files mode: only individually checked files.
    private List<RunFileNode> GetCheckedFiles()
    {
        var result    = new List<RunFileNode>();
        var showFiles = ShowFilesCheckBox.IsChecked == true;

        foreach (TreeViewItem topItem in FolderTree.Items)
        {
            if (topItem.Header is CheckBox)
            {
                // ── Movie folder ──────────────────────────────────────
                CollectFromFolderItem(topItem, showFiles, result);
            }
            else
            {
                // ── TV show: iterate season children ──────────────────
                foreach (TreeViewItem seasonItem in topItem.Items)
                    CollectFromFolderItem(seasonItem, showFiles, result);
            }
        }

        return result;
    }

    // Collects files from a single selectable folder item (movie or season).
    // In show-files mode: only individually checked file children are collected.
    // In folders mode: all .mkv files in the folder are collected if checked.
    private void CollectFromFolderItem(TreeViewItem folderItem, bool showFiles,
                                       List<RunFileNode> result)
    {
        if (folderItem.Header is not CheckBox folderCb) return;
        if (folderItem.Tag is not RunFolderNode folderNode) return;

        if (showFiles)
        {
            foreach (TreeViewItem fileItem in folderItem.Items)
            {
                if (fileItem.Header is CheckBox fileCb &&
                    fileCb.IsChecked == true &&
                    fileItem.Tag is RunFileNode fileNode)
                {
                    result.Add(fileNode);
                }
            }
        }
        else if (folderCb.IsChecked == true)
        {
            try
            {
                foreach (var title in JoinedTitles.List(_inputDirectory, folderNode.FolderName, _isTranscodeMode))
                {
                    var settingsFile = FileSettings.PathFor(_inputDirectory, _isTranscodeMode,
                                                            folderNode.FolderName, title.FileName);
                    result.Add(new RunFileNode
                    {
                        FolderName  = folderNode.FolderName,
                        Title       = title,
                        HasSettings = File.Exists(settingsFile)
                    });
                }
            }
            catch { /* Skip unreadable folders */ }
        }
    }

    // ── View Log right-click handler ──────────────────────────────────
    // Opens the session's Logs timestamp folder in Explorer so the user
    // can browse all log files from this run.
    private void ViewLogMenuItem_Click(object sender, RoutedEventArgs e)
    {
        var logFolder = Path.Combine(_outputDirectory, "Logs", _runTimestamp);
        if (!Directory.Exists(logFolder)) return;
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{logFolder}\"")
                { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not open log folder:\n{ex.Message}",
                "View Log", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ── Visual tree helper ────────────────────────────────────────────
    private static T? FindAncestor<T>(DependencyObject? element) where T : DependencyObject
    {
        while (element != null)
        {
            if (element is T target) return target;
            element = VisualTreeHelper.GetParent(element);
        }
        return null;
    }
}

// ── Data models for the TreeView nodes ───────────────────────────────

// Represents a movie/show folder in the TreeView
public class RunFolderNode
{
    public string FolderName { get; set; } = "";

    // Stored at tree-build time so the move worker can update the node's
    // background colour from a Dispatcher call without searching the tree.
    public TreeViewItem? TreeItem { get; set; }
}

// Represents an individual .mkv file, or a joined or split title
internal class RunFileNode
{
    public string FolderName  { get; set; } = "";
    public bool   HasSettings { get; set; }

    public required TitleFile Title { get; init; }

    // The .mkv file, or the name a joined title's file will have.
    public string FileName => Title.FileName;

    // A joined title's files, in order, with their cuts (JoinedTitles).
    public IReadOnlyList<JoinPart> Parts => Title.Parts;

    public bool IsJoined => Parts.Count > 0;
    public bool IsSplit  => Title.NewFiles.Count > 0;

    // The files this one writes.
    public IReadOnlyList<string> OutputFiles => Title.OutputFiles;

    // The files in Input this one is made from.
    public IReadOnlyList<string> SourceFiles =>
        IsJoined ? Parts.Select(part => part.File).ToList() : [FileName];
}
