// ============================================================
// FileItem.cs
// ------------------------------------------------------------
// Data models for the file browser TreeView.
//
// In WPF, TreeView nodes are bound to data objects rather than
// being created directly like WinForms TreeNode objects.
// Each class here represents one type of node in the tree.
// ============================================================

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace TranscodeTools;

// ── Base class for all tree nodes ────────────────────────────────────
// Contains the properties shared by both group nodes and file nodes.
// "abstract" means you can't create a TreeNode directly — you must
// use one of the subclasses below.
// In VB.NET: MustInherit Class TreeNode
public abstract class FileTreeNode : INotifyPropertyChanged
{
    // INotifyPropertyChanged tells WPF to update the UI when a property
    // changes — same pattern as the ObservableBase in Models.cs
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    // The display text shown in the TreeView
    private string _displayName = "";
    public string DisplayName
    {
        get => _displayName;
        set { _displayName = value; OnPropertyChanged(); }
    }

    // Bound to the tree row (FileTree's ItemContainerStyle in MainWindow.xaml).
    private bool _isExpanded;
    public bool IsExpanded
    {
        get => _isExpanded;
        set { _isExpanded = value; OnPropertyChanged(); }
    }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    // One of several files picked with Ctrl or Shift, to join. A TreeView
    // selects one row at a time, so these are marked beside it.
    private bool _isMarked;
    public bool IsMarked
    {
        get => _isMarked;
        set { _isMarked = value; OnPropertyChanged(); }
    }

    // Background colour — used to highlight files that have settings saved.
    // Brushes.Transparent = no highlight (default)
    // Brushes.Green = settings file exists
    private Brush _background = Brushes.Transparent;
    public Brush Background
    {
        get => _background;
        set { _background = value; OnPropertyChanged(); }
    }
}

// ── Group node — e.g. "Featurette", "Deleted" ────────────────────────
// Contains child FileNodes. Shown with [+] expand arrow in the TreeView.
public class FileGroupNode : FileTreeNode
{
    // ObservableCollection so the TreeView updates if children are added/removed
    public ObservableCollection<FileLeafNode> Children { get; } = new();

    // The category name used for filename matching, e.g. "featurette"
    // Stored lowercase so we can match against split filenames without
    // caring about case.
    public string CategoryKey { get; set; } = "";
}

// ── Leaf node — an individual file ───────────────────────────────────
// Represents one .mkv file. May be at the root level (plain movie)
// or nested under a FileGroupNode (extra/featurette/etc).
public class FileLeafNode : FileTreeNode
{
    // The short display name (no extension, no category suffix)
    // e.g. "Casino Royale (2006)" or "Gettler Raises Bond's Suspicions"

    // The full filename including extension, used to build the full path
    // e.g. "Casino Royale (2006).mkv" or "Gettler Raises Bond's Suspicions-deleted.mkv"
    public string FileName { get; set; } = "";

    // The parent group key if this is an extra, or null if it's a root-level movie.
    // e.g. "deleted" for a file named "Something-deleted.mkv"
    // null for "Casino Royale (2006).mkv"
    public string? GroupKey { get; set; }

    // The rows under this one, in order: the files a joined title is made from
    // (JoinedTitles; FileName is then the name the joined file will have), or
    // the new files a split one makes (SplitTitles). Empty for an ordinary file.
    public ObservableCollection<FileTreeNode> Rows { get; } = new();

    public List<FilePartNode>  Parts    => Rows.OfType<FilePartNode>().ToList();
    public List<SplitFileNode> NewFiles => Rows.OfType<SplitFileNode>().ToList();

    public bool HasRows  => Rows.Count > 0;
    public bool IsJoined => HasRows && Rows[0] is FilePartNode;
    public bool IsSplit  => HasRows && Rows[0] is SplitFileNode;

    // Shows on each of a split title's rows what it holds, after any change.
    public void ShowSplitTimes()
    {
        var rows = NewFiles;
        var kept = rows.Count(row => !row.LeftOut);
        for (var i = 0; i < rows.Count; i++)
            rows[i].ShowPlace(end: i + 1 < rows.Count ? rows[i + 1].Start : null,
                              canCombine: i > 0, canLeaveOut: rows[i].LeftOut || kept > 1);
    }

    // The files on disk this title is made from.
    public IReadOnlyList<string> SourceFiles =>
        IsJoined ? Parts.Select(part => part.FileName).ToList() : [FileName];

    // Set to true when the filename has no (YYYY) year pattern.
    // Drives the warning indicator in the FileLeafNode DataTemplate.
    private bool _hasYearWarning;
    public bool HasYearWarning
    {
        get => _hasYearWarning;
        set { _hasYearWarning = value; OnPropertyChanged(); }
    }

    // Set to true when ResolutionVerifyAlways is on and the resolution label
    // in the filename does not match what ffprobe reports.
    // Drives the orange warning indicator in the FileLeafNode DataTemplate.
    private bool _hasResolutionMismatch;
    public bool HasResolutionMismatch
    {
        get => _hasResolutionMismatch;
        set { _hasResolutionMismatch = value; OnPropertyChanged(); }
    }

    // True when the file has a saved settings record for the current mode.
    public bool HasSettings { get; set; }

    // Why the file's saved settings can't be used as they stand (saved for
    // the other GPU, unreadable, or naming tracks the file doesn't have),
    // or "" when there is no problem. Shown as the file's tooltip; the
    // file is shown red and won't run until its settings are saved again.
    private string _settingsProblem = "";
    public string SettingsProblem
    {
        get => _settingsProblem;
        set
        {
            _settingsProblem = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSettingsProblem));
        }
    }

    public bool HasSettingsProblem => _settingsProblem.Length > 0;

    // Tooltip text for the resolution mismatch warning.
    // e.g. "Resolution mismatch: filename says 1080p, ffprobe reports 2160p"
    private string _resolutionMismatchTooltip = "";
    public string ResolutionMismatchTooltip
    {
        get => _resolutionMismatchTooltip;
        set { _resolutionMismatchTooltip = value; OnPropertyChanged(); }
    }
}

// ── Part node — one file of a joined title ───────────────────────────
// Selecting it keeps the title's tracks on screen; Play plays the part.
// Its line shows what is kept of it when it has cuts (JoinCuts).
public class FilePartNode : FileTreeNode
{
    public required FileLeafNode Title { get; init; }

    private string _fileName = "";
    public string FileName
    {
        get => _fileName;
        set
        {
            _fileName = value;
            ShowName();
        }
    }

    // In seconds; null for the file's own start or end.
    public double? Start { get; private set; }
    public double? End   { get; private set; }

    public bool HasCuts => Start != null || End != null;

    public void SetCuts(double? start, double? end)
    {
        (Start, End) = (start, end);
        ShowName();
        OnPropertyChanged(nameof(HasCuts));
    }

    private void ShowName()
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(_fileName);
        DisplayName = HasCuts
            ? $"{name}  ({JoinCuts.Label(Start ?? 0)} - {(End is { } end ? JoinCuts.Label(end) : "end")})"
            : name;
    }
}

// ── Split row — one new file of a split title ────────────────────────
// Its name is typed in the row, without the ending that makes it an extra
// ("-featurette"), which is shown after it. Playing it opens the ripped file
// at its start.
public class SplitFileNode : FileTreeNode
{
    public FileLeafNode Title { get; }

    public SplitFileNode(FileLeafNode title, string fileName, double start, bool leftOut = false)
    {
        Title     = title;
        _fileName = fileName;
        Start     = start;
        _leftOut  = leftOut;
    }

    // With ".mkv".
    private string _fileName;
    public string FileName
    {
        get => _fileName;
        set
        {
            _fileName = value;
            OnPropertyChanged(nameof(TypedName));
            OnPropertyChanged(nameof(Ending));
        }
    }

    public string Ending    => SplitTitles.EndingOf(_fileName);
    public string TypedName => System.IO.Path.GetFileNameWithoutExtension(_fileName)[..^Ending.Length];

    // The file name for what was typed: it keeps this row's ending unless it
    // was typed with one of its own.
    public string FileNameFor(string typed) =>
        typed + (SplitTitles.EndingOf(typed + ".mkv").Length > 0 ? "" : Ending) + ".mkv";

    // Where it starts in the ripped file, in seconds.
    public double Start { get; set; }

    private bool _leftOut;
    public bool LeftOut
    {
        get => _leftOut;
        set
        {
            _leftOut = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsKept));
        }
    }

    public bool IsKept => !_leftOut;

    // "0:04:56 - 0:08:21", and what the row's menu offers (ShowSplitTimes).
    public string Times       { get; private set; } = "";
    public bool   CanCombine  { get; private set; }
    public bool   CanLeaveOut { get; private set; }

    public void ShowPlace(double? end, bool canCombine, bool canLeaveOut)
    {
        Times       = $"{JoinCuts.Label(Start)} - {(end is { } at ? JoinCuts.Label(at) : "end")}{(LeftOut ? "  left out" : "")}";
        CanCombine  = canCombine;
        CanLeaveOut = canLeaveOut;
        OnPropertyChanged(nameof(Times));
        OnPropertyChanged(nameof(CanCombine));
        OnPropertyChanged(nameof(CanLeaveOut));
    }

    public SplitPart ToPart() => new(FileName, Start, LeftOut);
}

// ── FOLDER LIST NODES (left panel) ───────────────────────────────────
//
// The left panel uses a TreeView with two node types:
//   FolderNode  — a movie folder, selectable directly (no children)
//   ShowNode    — a TV show folder, expandable (has SeasonNode children)
//   SeasonNode  — a season within a show, selectable

// ── Movie folder node ─────────────────────────────────────────────────
// Represents a single movie folder. Selecting it populates the file tree.
// FolderPath is the folder name relative to the input directory.
public class FolderNode : FileTreeNode
{
    public string FolderPath { get; set; } = "";

    // Set to true when the folder name has no (YYYY) year pattern.
    // Drives the warning indicator in the FolderNode DataTemplate.
    private bool _hasYearWarning;
    public bool HasYearWarning
    {
        get => _hasYearWarning;
        set { _hasYearWarning = value; OnPropertyChanged(); }
    }
}

// ── TV show node ──────────────────────────────────────────────────────
// Represents a TV show folder. Expanding it reveals SeasonNode children.
// Not directly selectable — user must select a season.
public class ShowNode : FileTreeNode
{
    public ObservableCollection<SeasonNode> Children { get; } = new();
}

// ── Season node ───────────────────────────────────────────────────────
// Represents one season within a TV show. Selecting it populates the
// file tree. FolderPath is relative to input directory, e.g.
// "Star Trek- Picard\Season 01" — used directly as _selectedMovieFolder.
// The show's own files are one too, with the show's folder as its path
// (ShowFolder).
public class SeasonNode : FileTreeNode
{
    public string FolderPath { get; set; } = "";
}
