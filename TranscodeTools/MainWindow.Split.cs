// ============================================================
// MainWindow.Split.cs
// ------------------------------------------------------------
// Remux's split titles in the file list (SplitTitles; Andy, 2026-12-28).
// Right-click a file, Split: its new files become rows under it. A row's
// name is typed in place, Enter going to the next; playing a row opens
// the file at its start, with buttons to move that start or split again.
// Every change is saved at once.
// ============================================================

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace TranscodeTools;

public partial class MainWindow
{
    // ── Making and undoing a split ───────────────────────────────────

    // A file with chapters asks which of them start a new file. One without
    // is split by hand, so it starts as one row.
    private async void Split_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not FileLeafNode { HasRows: false } leaf) return;
        var folder = _selectedMovieFolder;

        List<Chapter> chapters;
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            chapters = await FfprobeService.ProbeChaptersAsync(Path.Combine(_inputDirectory, folder, leaf.FileName));
        }
        catch (Exception ex)
        {
            // FfprobeService reports a failed probe as a plain Exception.
            Mouse.OverrideCursor = null;
            MessageDialog.Show(this, $"Could not read the file's chapters:\n{ex.Message}", "Split", DialogIcon.Error);
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
        if (folder != _selectedMovieFolder) return;   // another folder was opened meanwhile

        List<double> starts = [0];
        if (chapters.Count > 1)
        {
            if (SplitDialog.Show(this, chapters) is not { } picked) return;
            starts = [0, .. picked.Skip(1)];
        }

        foreach (var start in starts)
            leaf.Rows.Add(new SplitFileNode(leaf, UnusedSplitName(leaf), start));
        leaf.ShowSplitTimes();
        if (!SaveSplit(leaf))
        {
            leaf.Rows.Clear();
            return;
        }
        RelistFiles(leaf.FileName);
    }

    // The ripped file's track settings are its own, so they stay.
    private void UndoSplit_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not FileLeafNode { IsSplit: true } leaf) return;
        if (!ConfirmDialog.Show(this,
                $"Undo the split of {leaf.DisplayName}?\n\nThe names and times of its new files will be deleted. The file itself isn't touched.",
                "Undo Split", "Undo Split", cancelIsDefault: true))
            return;

        try
        {
            SplitTitles.Delete(_inputDirectory, _selectedMovieFolder, leaf.FileName);
        }
        catch (DirectoryNotFoundException)
        {
            // The record is gone already.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageDialog.Show(this, $"Could not undo the split:\n{ex.Message}", "Undo Split", DialogIcon.Error);
        }
        RelistFiles(leaf.FileName);
    }

    // False when it could not be saved, which the user has been told.
    private bool SaveSplit(FileLeafNode leaf)
    {
        try
        {
            SplitTitles.Save(_inputDirectory, _selectedMovieFolder, leaf.FileName, leaf.NewFiles.Select(row => row.ToPart()));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageDialog.Show(this, $"Could not save the split:\n{ex.Message}", "Split", DialogIcon.Error);
            return false;
        }
    }

    // ── The rows' menu ───────────────────────────────────────────────

    private void LeaveOut_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not SplitFileNode row) return;
        row.LeftOut = !row.LeftOut;
        row.Title.ShowSplitTimes();
        SaveSplit(row.Title);
    }

    // The row above then runs on to this one's end.
    private void CombineWithAbove_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not SplitFileNode { CanCombine: true } row) return;
        var leaf = row.Title;
        leaf.Rows.Remove(row);
        leaf.ShowSplitTimes();
        SaveSplit(leaf);
    }

    // ── The play window's buttons ────────────────────────────────────

    // For a split title or one of its rows. The window can stay open after the
    // list has moved on, so each button first checks that its row is still there.
    private IReadOnlyList<PlayCut> SplitCuts(FileLeafNode leaf, SplitFileNode? row)
    {
        var splitHere = new PlayCut("Split here", "This picture is the first one of a new file",
                                    Forward: true, at => SplitAt(leaf, at));
        return row == null
            ? [splitHere]
            : [new PlayCut("Start this file here", "This picture is the file's first one", Forward: true, at => StartAt(row, at)),
               splitHere];
    }

    private const string RowGone = "This file is no longer in the list. Play it again.";

    private string StartAt(SplitFileNode row, double at)
    {
        var rows  = row.Title.NewFiles;
        var index = rows.IndexOf(row);
        if (index < 0 || !Titles().Contains(row.Title)) return RowGone;
        if (index > 0 && at <= rows[index - 1].Start + SameTime) return "That is before the file above starts.";
        if (index + 1 < rows.Count && at >= rows[index + 1].Start - SameTime) return "That is after the next file starts.";

        row.Start = at;
        row.Title.ShowSplitTimes();
        return SaveSplit(row.Title) ? $"Starts at {JoinCuts.Label(at)}" : "Not saved";
    }

    // The player shows the whole ripped file, so the split can fall in another
    // row than the one played. The answer names the one it falls in, and the
    // new row is brought into view (Andy, 2026-12-28).
    private string SplitAt(FileLeafNode leaf, double at)
    {
        if (!Titles().Contains(leaf) || !leaf.IsSplit) return RowGone;
        var rows = leaf.NewFiles;
        if (rows.Any(row => Math.Abs(row.Start - at) <= SameTime)) return "A file starts here already.";

        var above = rows.LastOrDefault(row => row.Start < at);   // none before the first row's start
        var added = new SplitFileNode(leaf, UnusedSplitName(leaf), at);
        leaf.Rows.Insert(above == null ? 0 : rows.IndexOf(above) + 1, added);
        leaf.ShowSplitTimes();
        added.IsSelected = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => RowOf(added)?.BringIntoView());

        if (!SaveSplit(leaf)) return "Not saved";
        return above == null
            ? $"New file starts at {JoinCuts.Label(at)}"
            : $"Split at {JoinCuts.Label(at)}, in {above.TypedName}";
    }

    // The tree's own item for a row; null when its title or group is closed.
    private TreeViewItem? RowOf(SplitFileNode row)
    {
        var group = FileTree.Items.OfType<FileGroupNode>().FirstOrDefault(g => g.Children.Contains(row.Title));
        ItemsControl? list = group == null ? FileTree : Item(FileTree, group);
        return Item(Item(list, row.Title), row);

        static TreeViewItem? Item(ItemsControl? list, object node) =>
            list?.ItemContainerGenerator.ContainerFromItem(node) as TreeViewItem;
    }

    // Two times closer than this are one cut point, in seconds.
    private const double SameTime = 0.02;

    // ── Names ────────────────────────────────────────────────────────

    // The next numbered name, skipping any a row has already.
    private static string UnusedSplitName(FileLeafNode leaf)
    {
        for (var number = leaf.NewFiles.Count + 1; ; number++)
        {
            var name = SplitTitles.DefaultName(leaf.FileName, number);
            if (leaf.NewFiles.All(row => !row.FileName.Equals(name, StringComparison.OrdinalIgnoreCase))) return name;
        }
    }

    // A message about a name is up, which takes the keyboard from its box.
    private bool _checkingSplitName;

    // Saves the name in a row's box. False when it can't be used, which the
    // user is told; an empty box goes back to the name it had.
    private bool CommitSplitName(TextBox box)
    {
        if (_checkingSplitName) return true;
        if (box.DataContext is not SplitFileNode row) return true;

        var typed = box.Text.Trim();
        if (typed.Length == 0 || typed == row.TypedName)
        {
            ShowSavedName(box);
            return true;
        }

        var fileName = row.FileNameFor(typed);
        if (SplitNameProblem(row, fileName) is { } problem)
        {
            _checkingSplitName = true;
            MessageDialog.Show(this, $"\"{typed}\" can't be used.\n\n{problem}", "File Name", DialogIcon.Warning);
            _checkingSplitName = false;
            return false;
        }

        row.FileName = fileName;
        ShowSavedName(box);
        return SaveSplit(row.Title);
    }

    // The ripped file's own name can be used: the new files go to Output.
    private string? SplitNameProblem(SplitFileNode row, string fileName)
    {
        if (TitleNaming.FileNameProblem(fileName[..^".mkv".Length]) is { } problem) return problem;

        var taken = Titles()
            .SelectMany(title => title.IsSplit ? title.NewFiles.Where(r => r != row).Select(r => r.FileName) : [title.FileName])
            .Any(name => name.Equals(fileName, StringComparison.OrdinalIgnoreCase));
        return taken ? "Another file in this folder has that name." : null;
    }

    private static void ShowSavedName(TextBox box) =>
        box.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();

    // The tree doesn't select a row whose box was clicked.
    private void SplitName_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (((TextBox)sender).DataContext is SplitFileNode row) row.IsSelected = true;
    }

    // A name that can't be used isn't left in the box, looking saved.
    private void SplitName_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        var box = (TextBox)sender;
        if (!CommitSplitName(box)) ShowSavedName(box);
    }

    // Enter and Down go to the next name, Up to the one before, Esc puts the
    // name back.
    private void SplitName_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var box = (TextBox)sender;
        switch (e.Key)
        {
            case Key.Enter or Key.Down: if (CommitSplitName(box)) GoToName(box, 1); break;
            case Key.Up:                if (CommitSplitName(box)) GoToName(box, -1); break;
            case Key.Escape:            ShowSavedName(box); box.SelectAll(); break;
            // The number pad's signs open and close the tree's rows.
            case Key.Add:               box.SelectedText = "+"; box.CaretIndex = box.SelectionStart + 1; break;
            case Key.Subtract:          box.SelectedText = "-"; box.CaretIndex = box.SelectionStart + 1; break;
            case Key.Multiply:          break;   // * can't be in a file name
            default: return;
        }
        e.Handled = true;
    }

    // Goes to the name box of the next row that isn't left out, or stays.
    private static void GoToName(TextBox from, int step)
    {
        from.SelectAll();
        if (FindAncestor<TreeViewItem>(from) is not { } item) return;
        var list = ItemsControl.ItemsControlFromItemContainer(item);

        for (var i = list.ItemContainerGenerator.IndexFromContainer(item) + step; i >= 0 && i < list.Items.Count; i += step)
        {
            if (list.Items[i] is not SplitFileNode { LeftOut: false }) continue;
            if (list.ItemContainerGenerator.ContainerFromIndex(i) is TreeViewItem next && FindDescendant<TextBox>(next) is { } box)
            {
                box.Focus();
                box.SelectAll();
            }
            return;
        }
    }

    private static T? FindDescendant<T>(DependencyObject element) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            var child = VisualTreeHelper.GetChild(element, i);
            if ((child as T ?? FindDescendant<T>(child)) is { } found) return found;
        }
        return null;
    }
}
