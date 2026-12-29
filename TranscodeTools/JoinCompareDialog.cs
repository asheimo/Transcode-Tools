// ============================================================
// JoinCompareDialog.cs
// ------------------------------------------------------------
// The table shown when files picked for Join don't match (Andy,
// 2026-12-28): what each part is, with the rows that differ coloured
// and saying what that means. Close is the only button when any row
// stops the join; otherwise Cancel, the default, or Join Anyway.
// Laid out by ThemedDialog like the other app-styled boxes.
// ============================================================

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TranscodeTools;

internal static class JoinCompareDialog
{
    // Red as a file whose settings are blocked; amber as the year warning.
    private static readonly Brush StopBrush  = new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35));
    private static readonly Brush CheckBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xCC, 0x00));

    // True for Join Anyway.
    public static bool Show(Window owner, IReadOnlyList<string> parts, IReadOnlyList<JoinRow> rows)
    {
        var canJoin = rows.All(row => row.Verdict != JoinVerdict.CannotJoin);

        var content = new StackPanel();
        content.Children.Add(ThemedDialog.MessageText(canJoin
            ? "These files are different in a way that may show in the joined file. Check that it plays."
            : "These files can't be joined."));
        for (var i = 0; i < parts.Count; i++)
        {
            var name = ThemedDialog.MessageText($"Part {i + 1}: {Path.GetFileNameWithoutExtension(parts[i])}");
            name.Margin = new Thickness(0, i == 0 ? 12 : 2, 0, 0);
            content.Children.Add(name);
        }
        content.Children.Add(new ScrollViewer
        {
            Content                       = Table(parts.Count, rows),
            MaxWidth                      = 760,
            MaxHeight                     = 420,
            Margin                        = new Thickness(0, 12, 0, 0),
            VerticalScrollBarVisibility   = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        });

        // IsCancel closes the dialog with no result on click or Esc.
        var cancel = ThemedDialog.MakeButton(canJoin ? "Cancel" : "Close", accent: true);
        cancel.IsCancel  = true;
        cancel.IsDefault = true;
        if (!canJoin)
        {
            ThemedDialog.Build(owner, "Join", content, DialogIcon.Warning, cancel).ShowDialog();
            return false;
        }

        var join = ThemedDialog.MakeButton("Join Anyway", accent: false);
        var win  = ThemedDialog.Build(owner, "Join", content, DialogIcon.Warning, cancel, join);
        join.Click += (_, _) => win.DialogResult = true;
        return win.ShowDialog() == true;
    }

    // A row per thing compared, a column per part, and what a difference means.
    private static Grid Table(int partCount, IReadOnlyList<JoinRow> rows)
    {
        var grid = new Grid();
        for (var i = 0; i < partCount + 2; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        AddRow(grid, ["", .. Enumerable.Range(1, partCount).Select(n => $"Part {n}"), ""], null, bold: true);
        foreach (var row in rows)
        {
            var (meaning, brush) = row.Verdict switch
            {
                JoinVerdict.CannotJoin => ("Can't join", StopBrush),
                JoinVerdict.Differs    => ("Different, check it plays", CheckBrush),
                _                      => ("", null),
            };
            AddRow(grid, [row.Label, .. row.Values, meaning], brush, bold: false);
        }
        return grid;
    }

    private static void AddRow(Grid grid, IReadOnlyList<string> cells, Brush? highlight, bool bold)
    {
        var at = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var i = 0; i < cells.Count; i++)
        {
            var text = new TextBlock { Text = cells[i], FontSize = 13 };
            if (bold) text.FontWeight = FontWeights.SemiBold;
            // Black on the amber, where the dark theme's light text can't be read.
            if (highlight == CheckBrush) text.Foreground = Brushes.Black;
            else text.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");

            var cell = new Border
            {
                Child           = text,
                Background      = highlight,
                Padding         = new Thickness(8, 4, 8, 4),
                BorderThickness = new Thickness(0, 0, 0, 1),
            };
            cell.SetResourceReference(Border.BorderBrushProperty, "BorderColor");
            Grid.SetRow(cell, at);
            Grid.SetColumn(cell, i);
            grid.Children.Add(cell);
        }
    }
}
