// ============================================================
// EpisodeFixDialog.cs
// ------------------------------------------------------------
// "Did you mean": Apply's list of episodes typed rather than picked
// from the show's episode list, each with the entry suggested for it
// (TitleNaming.Suggestion), ticked. Laid out like Remux's Title Case
// Corrections box (Andy, 2026-11-27): typed -> suggested per line, a
// box beside each. Apply takes the ticked suggestions; an unticked
// line is saved as typed. Cancel stops the Apply.
//
// Built in code, like ConfirmDialog. Controls made in code miss
// implicit styles, so colours and button styles are set as resource
// references, which also follow a light/dark switch.
// ============================================================

using System.Windows;
using System.Windows.Controls;

namespace TranscodeTools;

internal static class EpisodeFixDialog
{
    // One line: the title, what was typed, and the suggestion.
    public sealed record Item(string Number, string Typed, string Suggested);

    // Which suggestions were ticked, in the items' order; null for Cancel,
    // Esc or closing.
    public static IReadOnlyList<bool>? Show(Window owner, IReadOnlyList<Item> items)
    {
        var win = new Window
        {
            Title                 = "Did You Mean",
            Owner                 = owner,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width                 = 720,
            Height                = 360,
            MinWidth              = 480,
            MinHeight             = 200,
            ResizeMode            = ResizeMode.CanResizeWithGrip,
            ShowInTaskbar         = false,
        };
        win.SetResourceReference(Control.BackgroundProperty, "WindowBg");

        var header = new TextBlock
        {
            Text         = "These episodes were typed, not picked from the show's episode list. Each ticked line is saved as " +
                           "the episode suggested for it; untick any to keep it as typed. Cancel saves nothing.",
            FontSize     = 13,
            TextWrapping = TextWrapping.Wrap,
            Margin       = new Thickness(0, 0, 0, 8),
        };
        header.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");

        var stack = new StackPanel();
        var boxes = new List<CheckBox>();
        foreach (var item in items)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(Text($"Title {item.Number}:", "SubtleForeground", bold: false));
            line.Children.Add(Text(item.Typed, "SubtleForeground", bold: false));
            line.Children.Add(Text("→", "SubtleForeground", bold: false));
            line.Children.Add(Text(item.Suggested, "ForegroundColor", bold: true));

            var box = new CheckBox { IsChecked = true, Margin = new Thickness(0, 3, 0, 3), Content = line };
            box.SetResourceReference(Control.ForegroundProperty, "ForegroundColor");
            stack.Children.Add(box);
            boxes.Add(box);
        }
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack };

        var cancel = new Button { Content = "Cancel", Width = 80, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        cancel.SetResourceReference(FrameworkElement.StyleProperty, "FlatButton");

        var apply = new Button { Content = "Apply", Width = 80, IsDefault = true };
        apply.SetResourceReference(FrameworkElement.StyleProperty, "AccentButton");

        // Read before the window closes.
        IReadOnlyList<bool>? ticked = null;
        apply.Click += (_, _) =>
        {
            ticked = boxes.Select(b => b.IsChecked == true).ToList();
            win.DialogResult = true;
        };

        var buttons = new StackPanel
        {
            Orientation         = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin              = new Thickness(0, 8, 0, 0),
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(apply);
        ThemedDialog.UseArrowKeys(win, startOnButtons: true, cancel, apply);

        var panel = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(header);
        panel.Children.Add(buttons);
        panel.Children.Add(scroll);
        win.Content = panel;

        return win.ShowDialog() == true ? ticked : null;
    }

    private static TextBlock Text(string text, string brushKey, bool bold)
    {
        var block = new TextBlock
        {
            Text       = text,
            FontSize   = 12,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            Margin     = new Thickness(0, 0, 6, 0),
        };
        block.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        return block;
    }
}
