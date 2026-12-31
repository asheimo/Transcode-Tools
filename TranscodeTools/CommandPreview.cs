// ============================================================
// CommandPreview.cs
// ------------------------------------------------------------
// The View Command window: the command for what is saved, the command
// for what is on screen, or both when they differ, with the differences
// highlighted (Andy, 2026-12-30). MainWindow decides which to show.
// ============================================================

using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace TranscodeTools;

// One command and whether it comes from the saved settings.
internal sealed record CommandView(string Command, bool IsSaved);

internal static partial class CommandPreview
{
    private static readonly Brush NotSavedBrush  = Frozen("#E53935");
    private static readonly Brush DifferentBrush = Frozen("#FFC107");

    // note: a line above the commands, or null.
    public static void Show(Window owner, string fileName, string? note, IReadOnlyList<CommandView> views)
    {
        var win = new Window
        {
            Title                 = $"Command — {fileName}",
            Width                 = 800,
            Height                = views.Count > 1 ? 560 : 320,
            MinWidth              = 400,
            MinHeight             = views.Count > 1 ? 320 : 200,
            Owner                 = owner,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background            = Themed("WindowBg"),
            ResizeMode            = ResizeMode.CanResizeWithGrip,
            ShowInTaskbar         = false,
        };

        var grid = new Grid { Margin = new Thickness(12) };
        if (note != null)
            AddRow(grid, GridLength.Auto, new TextBlock
            {
                Text         = note,
                TextWrapping = TextWrapping.Wrap,
                Foreground   = Themed("ForegroundColor"),
                Margin       = new Thickness(0, 0, 0, 12),
            });

        var parts  = views.Select(view => Parts().Matches(view.Command).Select(m => m.Value).ToList()).ToList();
        for (int i = 0; i < views.Count; i++)
        {
            var shared = parts.Count > 1 ? SharedParts(parts[i], parts[1 - i]) : null;
            var box    = CommandBox(parts[i], shared);

            AddRow(grid, GridLength.Auto, Heading(views[i]));
            AddRow(grid, new GridLength(1, GridUnitType.Star), box);

            // Selected on opening, so Ctrl+C copies it without a click.
            if (views.Count == 1)
                win.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        }

        win.Content = grid;
        win.ShowDialog();
    }

    private static void AddRow(Grid grid, GridLength height, UIElement content)
    {
        Grid.SetRow(content, grid.RowDefinitions.Count);
        grid.RowDefinitions.Add(new RowDefinition { Height = height });
        grid.Children.Add(content);
    }

    // "Saved settings" or "Current settings - Not Saved", with the
    // command's own Copy button at the right.
    private static DockPanel Heading(CommandView view)
    {
        var copy = new Button { Content = "Copy to Clipboard", Style = (Style)Application.Current.FindResource("FlatButton") };
        copy.Click += (_, _) =>
        {
            Clipboard.SetText(view.Command);
            copy.Content = "Copied!";
        };
        DockPanel.SetDock(copy, Dock.Right);

        var label = new TextBlock
        {
            FontWeight        = FontWeights.SemiBold,
            Foreground        = Themed("ForegroundColor"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (view.IsSaved)
        {
            label.Text = "Saved settings";
        }
        else
        {
            label.Inlines.Add("Current settings - ");
            label.Inlines.Add(new Run("Not Saved") { Foreground = NotSavedBrush });
        }

        return new DockPanel { Margin = new Thickness(0, 0, 0, 6), Children = { copy, label } };
    }

    // shared: which parts the other command has too; the rest are
    // highlighted. Null highlights nothing.
    private static RichTextBox CommandBox(List<string> parts, bool[]? shared)
    {
        var text = new Paragraph { Margin = new Thickness(0) };
        for (int i = 0; i < parts.Count; i++)
        {
            if (i > 0) text.Inlines.Add(" ");
            var run = new Run(parts[i]);
            if (shared != null && !shared[i])
            {
                run.Background = DifferentBrush;
                run.Foreground = Brushes.Black;
            }
            text.Inlines.Add(run);
        }

        return new RichTextBox(new FlowDocument(text) { PagePadding = new Thickness(0) })
        {
            IsReadOnly                  = true,
            IsReadOnlyCaretVisible      = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily                  = new FontFamily("Consolas"),
            FontSize                    = 12,
            Foreground                  = Themed("ForegroundColor"),
            Background                  = Themed("SurfaceBg"),
            BorderBrush                 = Themed("BorderColor"),
            BorderThickness             = new Thickness(1),
            Padding                     = new Thickness(8),
            Margin                      = new Thickness(0, 0, 0, 12),
        };
    }

    // Marks the parts that belong to the longest series of parts, in order,
    // that both commands have.
    private static bool[] SharedParts(List<string> parts, List<string> other)
    {
        var longest = new int[parts.Count + 1, other.Count + 1];
        for (int i = parts.Count - 1; i >= 0; i--)
            for (int j = other.Count - 1; j >= 0; j--)
                longest[i, j] = parts[i] == other[j]
                    ? longest[i + 1, j + 1] + 1
                    : Math.Max(longest[i + 1, j], longest[i, j + 1]);

        var shared = new bool[parts.Count];
        for (int i = 0, j = 0; i < parts.Count && j < other.Count;)
        {
            if (parts[i] == other[j]) { shared[i] = true; i++; j++; }
            else if (longest[i + 1, j] >= longest[i, j + 1]) i++;
            else j++;
        }
        return shared;
    }

    // Splits a command into its parts: a flag with its value ("-cq 19"), or
    // a flag or path on its own. A space inside quotes doesn't split.
    [GeneratedRegex("""(?:"[^"]*"|[^\s"])+(?:\s+(?!-)(?:"[^"]*"|[^\s"])+)?""")]
    private static partial Regex Parts();

    private static Brush Themed(string key) => (Brush)Application.Current.FindResource(key);

    private static Brush Frozen(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
