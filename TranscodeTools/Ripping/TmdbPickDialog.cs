// ============================================================
// TmdbPickDialog.cs
// ------------------------------------------------------------
// The list Rip mode's Find shows: one line per TMDB match, its title
// and year, with the first line of its plot under it (the whole plot
// in its tooltip). Pick, or a double-click, picks the selected match.
//
// Built in code, like ConfirmDialog. Controls made in code miss
// implicit styles, so colours and button styles are set as resource
// references, which also follow a light/dark switch.
// ============================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TranscodeTools;

internal static class TmdbPickDialog
{
    // The match picked; null for Cancel, Esc or closing.
    public static TmdbMatch? Show(Window owner, string query, IReadOnlyList<TmdbResult> results)
    {
        var win = new Window
        {
            Title                 = $"Find: {query}",
            Owner                 = owner,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width                 = 600,
            Height                = 440,
            MinWidth              = 400,
            MinHeight             = 260,
            ShowInTaskbar         = false,
        };
        win.SetResourceReference(Control.BackgroundProperty, "WindowBg");

        var list = new ListBox
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Margin                     = new Thickness(0, 0, 0, 12),
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        list.SetResourceReference(Control.BackgroundProperty,  "PanelBg");
        list.SetResourceReference(Control.ForegroundProperty,  "ForegroundColor");
        list.SetResourceReference(Control.BorderBrushProperty, "BorderColor");

        foreach (var result in results)
        {
            var title = new TextBlock
            {
                Text         = result.Match.Year.Length > 0 ? $"{result.Match.Title} ({result.Match.Year})" : result.Match.Title,
                FontSize     = 13,
                FontWeight   = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            title.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");

            var plot = new TextBlock
            {
                Text         = result.Overview.Length > 0 ? result.Overview : "No plot on TMDB.",
                FontSize     = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            plot.SetResourceReference(TextBlock.ForegroundProperty, "SubtleForeground");

            var item = new StackPanel { Margin = new Thickness(4, 3, 4, 3) };
            item.Children.Add(title);
            item.Children.Add(plot);

            list.Items.Add(new ListBoxItem
            {
                Content = item,
                Tag     = result.Match,
                ToolTip = result.Overview.Length > 0
                    ? new TextBlock { Text = result.Overview, TextWrapping = TextWrapping.Wrap, MaxWidth = 480 }
                    : null,
            });
        }
        list.SelectedIndex = 0;

        var cancel = new Button { Content = "Cancel", Width = 80, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        cancel.SetResourceReference(FrameworkElement.StyleProperty, "FlatButton");

        var pick = new Button { Content = "Pick", Width = 80, IsDefault = true };
        pick.SetResourceReference(FrameworkElement.StyleProperty, "AccentButton");
        pick.Click += (_, _) => { if (list.SelectedItem != null) win.DialogResult = true; };
        list.SelectionChanged += (_, _) => pick.IsEnabled = list.SelectedItem != null;
        list.MouseDoubleClick += (_, e) =>
        {
            if (ItemsControl.ContainerFromElement(list, (DependencyObject)e.OriginalSource) is ListBoxItem)
                win.DialogResult = true;
        };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(cancel);
        buttons.Children.Add(pick);

        var panel = new DockPanel { Margin = new Thickness(16) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(buttons);
        panel.Children.Add(list);
        win.Content = panel;

        win.Loaded += (_, _) => { list.Focus(); Keyboard.Focus(list.SelectedItem as ListBoxItem ?? (IInputElement)list); };

        return win.ShowDialog() == true ? (list.SelectedItem as ListBoxItem)?.Tag as TmdbMatch : null;
    }
}
