// ============================================================
// SplitDialog.cs
// ------------------------------------------------------------
// The box Split opens on a file with chapters (Andy, 2026-12-28): its
// chapters with a tick for each one that starts a new file. An unticked
// chapter stays with the one above it, so an episode of several chapters
// stays whole.
// ============================================================

using System.Windows;
using System.Windows.Controls;

namespace TranscodeTools;

// A chapter: its name, and its start and length in seconds.
internal sealed record Chapter(string Name, double Start, double Length);

internal static class SplitDialog
{
    // Where the new files start, or null for Cancel.
    public static List<double>? Show(Window owner, IReadOnlyList<Chapter> chapters)
    {
        var table = new Grid();
        for (var i = 0; i < 3; i++)
            table.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        AddRow(table, Text("Starts a new file", bold: true), Text("Start", bold: true), Text("Length", bold: true));

        var ticks = new List<CheckBox>();
        foreach (var chapter in chapters)
        {
            var tick = new CheckBox { Content = Text(chapter.Name) };
            AddRow(table, tick, Text(JoinCuts.Label(chapter.Start)), Text(LengthLabel(chapter.Length)));
            ticks.Add(tick);
        }
        // The first new file starts here whatever else is ticked.
        ticks[0].IsChecked = true;
        ticks[0].IsEnabled = false;

        var count   = Text("");
        var tickAll = ThemedDialog.MakeButton("Tick All", accent: false);
        var untick  = ThemedDialog.MakeButton("Untick All", accent: false);
        untick.Margin = new Thickness(8, 0, 16, 0);
        tickAll.Click += (_, _) => TickRest(true);
        untick.Click  += (_, _) => TickRest(false);

        void TickRest(bool ticked)
        {
            foreach (var tick in ticks.Skip(1)) tick.IsChecked = ticked;
        }

        void ShowCount()
        {
            var files = ticks.Count(tick => tick.IsChecked == true);
            count.Text = files == 1 ? "Makes 1 file" : $"Makes {files} files";
        }
        foreach (var tick in ticks)
        {
            tick.Checked   += (_, _) => ShowCount();
            tick.Unchecked += (_, _) => ShowCount();
        }
        ShowCount();

        var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 8) };
        tools.Children.Add(tickAll);
        tools.Children.Add(untick);
        tools.Children.Add(count);

        var content = new StackPanel();
        content.Children.Add(ThemedDialog.MessageText(
            "Tick each chapter that starts a new file. An unticked chapter stays with the one above it."));
        content.Children.Add(tools);
        content.Children.Add(new ScrollViewer
        {
            Content                     = table,
            MaxHeight                   = 460,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        });

        // IsCancel closes the dialog with no result on click or Esc.
        var cancel = ThemedDialog.MakeButton("Cancel", accent: false);
        cancel.IsCancel = true;
        var split = ThemedDialog.MakeButton("Split", accent: true);
        split.IsDefault = true;

        var win = ThemedDialog.Build(owner, "Split", content, DialogIcon.None, cancel, split);
        split.Click += (_, _) => win.DialogResult = true;
        return win.ShowDialog() == true
            ? chapters.Where((_, i) => ticks[i].IsChecked == true).Select(chapter => chapter.Start).ToList()
            : null;
    }

    private static TextBlock Text(string text, bool bold = false)
    {
        var block = new TextBlock { Text = text, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
        if (bold) block.FontWeight = FontWeights.SemiBold;
        block.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");
        return block;
    }

    private static void AddRow(Grid table, params FrameworkElement[] cells)
    {
        var at = table.RowDefinitions.Count;
        table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var i = 0; i < cells.Length; i++)
        {
            cells[i].Margin = new Thickness(0, 3, 32, 3);
            Grid.SetRow(cells[i], at);
            Grid.SetColumn(cells[i], i);
            table.Children.Add(cells[i]);
        }
    }

    // A scrap's length would read 0:00:00.
    private static string LengthLabel(double seconds) =>
        seconds < 10 ? $"{seconds:0.0} s" : JoinCuts.Label(seconds);
}
