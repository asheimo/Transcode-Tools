// ============================================================
// FindPickDialog.cs
// ------------------------------------------------------------
// The list Rip mode's Find shows: one line per match from one lookup
// source (TMDB or TheTVDB), its title and year marked Movie or TV, with
// the first line of its plot under it (the whole plot in its tooltip).
// Pick, or a double-click, picks the selected match. When another source
// is active the list offers "Search <next source>", which closes it for
// that source's list (Andy, 2026-12-08). For a disc's name the list ends
// with "No match: name it as a Movie / TV show", which then asks which
// (Andy, 2026-11-27). Under the list, the source's credit its terms ask
// for (Attribution). Above the buttons, for the disc's list, a box saying
// the series has episodes from more than one season on a disc: enabled
// only while a TV show is selected, ticked for a show on Preferences'
// "Discs that span multiple seasons", and taken as the answer on Pick
// (Andy, 2026-12-09, ripping item 7 part 3).
// For a TV disc, ChooseSeason then asks which season the disc holds
// (Andy, 2026-11-30), unless the box was ticked.
//
// Built in code, like ConfirmDialog. Controls made in code miss
// implicit styles, so colours and button styles are set as resource
// references, which also follow a light/dark switch.
// ============================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TranscodeTools;

// What Find picked: a match and its kind, or no match (Match null) and
// the kind chosen for it. SpansSeasons: the box saying the show's discs
// hold more than one season was ticked; false for anything but a show.
public sealed record FindPick(MediaMatch? Match, MediaKind Kind, bool SpansSeasons = false);

internal static class FindPickDialog
{
    // Tag the "No match" and "Search <next source>" lines in the list.
    private static readonly object NoMatch    = new();
    private static readonly object SearchNext = new();

    // The pick; null for Cancel, Esc, closing, or the "Search <next>" line,
    // which sets `searchNext`. `offerNoMatch` ends the list with the "No
    // match" line; `nextSource`, when there is one, adds "Search <it>"
    // before that. `spansSeasons`, given for the disc's list (null for a
    // Multiple Titles row, which finds movies), says whether a show is on
    // the list of shows spanning seasons, and adds the box for it.
    public static FindPick? Show(Window owner, string query, MatchSource source, IReadOnlyList<LookupResult> results,
                                 bool offerNoMatch, MatchSource? nextSource, Func<MediaMatch, bool>? spansSeasons,
                                 out bool searchNext)
    {
        searchNext = false;
        var win = new Window
        {
            Title                 = $"Find: {query} ({Lookup.Label(source)})",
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

            var kind = new TextBlock
            {
                Text     = result.Kind == MediaKind.Tv ? "TV" : "Movie",
                FontSize = 12,
                Margin   = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            kind.SetResourceReference(TextBlock.ForegroundProperty, "SubtleForeground");

            var heading = new DockPanel();
            DockPanel.SetDock(kind, Dock.Right);
            heading.Children.Add(kind);
            heading.Children.Add(title);

            var plot = new TextBlock
            {
                Text         = result.Overview.Length > 0 ? result.Overview : $"No plot on {Lookup.Label(source)}.",
                FontSize     = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            plot.SetResourceReference(TextBlock.ForegroundProperty, "SubtleForeground");

            var item = new StackPanel { Margin = new Thickness(4, 3, 4, 3) };
            item.Children.Add(heading);
            item.Children.Add(plot);

            list.Items.Add(new ListBoxItem
            {
                Content = item,
                Tag     = result,
                ToolTip = result.Overview.Length > 0
                    ? new TextBlock { Text = result.Overview, TextWrapping = TextWrapping.Wrap, MaxWidth = 480 }
                    : null,
            });
        }
        if (nextSource is { } next)
            list.Items.Add(new ListBoxItem { Content = ActionLine($"Search {Lookup.Label(next)}"), Tag = SearchNext });
        if (offerNoMatch)
            list.Items.Add(new ListBoxItem { Content = ActionLine("No match: name it as a Movie / TV show"), Tag = NoMatch });
        var spans = new CheckBox
        {
            Content    = "This series has episodes from more than one season on a single disc",
            Margin     = new Thickness(0, 0, 0, 12),
            Visibility = spansSeasons != null ? Visibility.Visible : Visibility.Collapsed,
        };
        spans.SetResourceReference(Control.ForegroundProperty, "ForegroundColor");

        var cancel = new Button { Content = "Cancel", Width = 80, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        cancel.SetResourceReference(FrameworkElement.StyleProperty, "FlatButton");

        var pick = new Button { Content = "Pick", Width = 80, IsDefault = true };
        pick.SetResourceReference(FrameworkElement.StyleProperty, "AccentButton");
        pick.Click += (_, _) => { if (list.SelectedItem != null) win.DialogResult = true; };
        list.SelectionChanged += (_, _) =>
        {
            pick.IsEnabled = list.SelectedItem != null;
            // Follows the selected line: a show's answer as the list has it.
            var show = (list.SelectedItem as ListBoxItem)?.Tag is LookupResult { Kind: MediaKind.Tv } tv ? tv : null;
            spans.IsEnabled = show != null;
            spans.IsChecked = show != null && spansSeasons?.Invoke(show.Match) == true;
        };
        list.SelectedIndex = list.Items.Count > 0 ? 0 : -1;
        list.MouseDoubleClick += (_, e) =>
        {
            if (ItemsControl.ContainerFromElement(list, (DependencyObject)e.OriginalSource) is ListBoxItem)
                win.DialogResult = true;
        };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(cancel);
        buttons.Children.Add(pick);
        ThemedDialog.UseArrowKeys(win, startOnButtons: false, cancel, pick);

        var credit = (FrameworkElement)Attribution.For(source);
        credit.Margin = new Thickness(0, 0, 0, 12);

        var panel = new DockPanel { Margin = new Thickness(16) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        DockPanel.SetDock(spans, Dock.Bottom);
        DockPanel.SetDock(credit, Dock.Bottom);
        panel.Children.Add(buttons);
        panel.Children.Add(spans);
        panel.Children.Add(credit);
        panel.Children.Add(list);
        win.Content = panel;

        win.Loaded += (_, _) => { list.Focus(); Keyboard.Focus(list.SelectedItem as ListBoxItem ?? (IInputElement)list); };

        if (win.ShowDialog() != true) return null;
        var tag = (list.SelectedItem as ListBoxItem)?.Tag;
        if (tag == SearchNext)
        {
            searchNext = true;
            return null;
        }
        return tag switch
        {
            LookupResult result => new FindPick(result.Match, result.Kind,
                                                result.Kind == MediaKind.Tv && spans.IsChecked == true),
            _ when tag == NoMatch => ChooseKind(owner, query) is { } kind ? new FindPick(null, kind) : null,
            _ => null,
        };
    }

    // A line that does something rather than pick a match: italic.
    private static TextBlock ActionLine(string text)
    {
        var line = new TextBlock
        {
            Text      = text,
            FontSize  = 13,
            FontStyle = FontStyles.Italic,
            Margin    = new Thickness(4, 6, 4, 6),
        };
        line.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");
        return line;
    }

    // After "No match": whether the disc is a movie or a TV show. Null for
    // Cancel, Esc or closing.
    private static MediaKind? ChooseKind(Window owner, string query)
    {
        var win = new Window
        {
            Title                 = "No Match",
            Owner                 = owner,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent         = SizeToContent.WidthAndHeight,
            ResizeMode            = ResizeMode.NoResize,
            ShowInTaskbar         = false,
            MinWidth              = 340,
        };
        win.SetResourceReference(Control.BackgroundProperty, "WindowBg");

        var text = new TextBlock
        {
            Text         = $"Name \"{query}\" as a movie or a TV show?",
            FontSize     = 13,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth     = 460,
            Margin       = new Thickness(0, 0, 0, 16),
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");

        MediaKind? chosen = null;
        var cancel = new Button { Content = "Cancel", Width = 80, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        cancel.SetResourceReference(FrameworkElement.StyleProperty, "FlatButton");

        var movie = new Button { Content = "Movie", Width = 80, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
        movie.SetResourceReference(FrameworkElement.StyleProperty, "AccentButton");
        movie.Click += (_, _) => { chosen = MediaKind.Movie; win.DialogResult = true; };

        var tv = new Button { Content = "TV show", Width = 80 };
        tv.SetResourceReference(FrameworkElement.StyleProperty, "FlatButton");
        tv.Click += (_, _) => { chosen = MediaKind.Tv; win.DialogResult = true; };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(cancel);
        buttons.Children.Add(movie);
        buttons.Children.Add(tv);
        ThemedDialog.UseArrowKeys(win, startOnButtons: true, cancel, movie, tv);

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(text);
        panel.Children.Add(buttons);
        win.Content = panel;

        return win.ShowDialog() == true ? chosen : null;
    }

    // Which season a TV disc holds: picked from the show's seasons on its source,
    // Specials (season 0) last, or with no season list (a No match disc)
    // typed as a number, 0 for Specials, up to four digits; anything else
    // is refused with a message and the box stays open (Andy, 2026-11-30,
    // from I-T4). Null for Cancel, Esc or closing.
    // `label`, when given, names each season in the list in place of
    // "Season 01" (the DVD seasons, "DVD Season 1 (aired seasons 1-2)").
    public static int? ChooseSeason(Window owner, string show, IReadOnlyList<int> seasons, Func<int, string>? label = null)
    {
        var win = new Window
        {
            Title                 = "Season",
            Owner                 = owner,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent         = SizeToContent.WidthAndHeight,
            ResizeMode            = ResizeMode.NoResize,
            ShowInTaskbar         = false,
            MinWidth              = 340,
        };
        win.SetResourceReference(Control.BackgroundProperty, "WindowBg");

        var text = new TextBlock
        {
            Text         = $"Which season of {show} is on this disc?",
            FontSize     = 13,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth     = 460,
            Margin       = new Thickness(0, 0, 0, 12),
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");

        ListBox? list = null;
        TextBox? number = null;
        UIElement choice;
        if (seasons.Count > 0)
        {
            list = new ListBox { MaxHeight = 300, Margin = new Thickness(0, 0, 0, 16) };
            list.SetResourceReference(Control.BackgroundProperty,  "PanelBg");
            list.SetResourceReference(Control.ForegroundProperty,  "ForegroundColor");
            list.SetResourceReference(Control.BorderBrushProperty, "BorderColor");
            foreach (var season in seasons.Where(n => n > 0).OrderBy(n => n).Concat(seasons.Where(n => n == 0)))
                list.Items.Add(new ListBoxItem
                {
                    Content = season == 0 ? "Specials (Season 00)" : label?.Invoke(season) ?? TitleNaming.SeasonFolder(season),
                    Tag     = season,
                    Padding = new Thickness(4, 3, 4, 3),
                });
            list.SelectedIndex = 0;
            choice = list;
        }
        else
        {
            var hint = new TextBlock { Text = "Season number (0 for Specials):", FontSize = 13, Margin = new Thickness(0, 0, 0, 4) };
            hint.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");
            number = new TextBox { Width = 80, MaxLength = 4, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 16) };
            var stack = new StackPanel();
            stack.Children.Add(hint);
            stack.Children.Add(number);
            choice = stack;
        }

        int? chosen = null;
        var cancel = new Button { Content = "Cancel", Width = 80, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        cancel.SetResourceReference(FrameworkElement.StyleProperty, "FlatButton");

        var ok = new Button { Content = "OK", Width = 80, IsDefault = true };
        ok.SetResourceReference(FrameworkElement.StyleProperty, "AccentButton");
        ok.Click += (_, _) =>
        {
            if (list != null)
            {
                chosen = (list.SelectedItem as ListBoxItem)?.Tag as int?;
            }
            else
            {
                var typed = number!.Text.Trim();
                if (typed.Length == 0 || !typed.All(char.IsAsciiDigit))
                {
                    MessageDialog.Show(win, "Invalid entry, use numerals only.", "Season", DialogIcon.Warning);
                    number.Focus();
                    number.SelectAll();
                    return;
                }
                chosen = int.Parse(typed);
            }
            if (chosen != null) win.DialogResult = true;
        };
        if (list != null)
            list.MouseDoubleClick += (_, e) =>
            {
                if (ItemsControl.ContainerFromElement(list, (DependencyObject)e.OriginalSource) is ListBoxItem item)
                {
                    chosen = item.Tag as int?;
                    win.DialogResult = true;
                }
            };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        ThemedDialog.UseArrowKeys(win, startOnButtons: false, cancel, ok);

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(text);
        panel.Children.Add(choice);
        panel.Children.Add(buttons);
        win.Content = panel;

        win.Loaded += (_, _) =>
        {
            if (list != null) Keyboard.Focus(list.SelectedItem as ListBoxItem ?? (IInputElement)list);
            else Keyboard.Focus(number);
        };

        return win.ShowDialog() == true ? chosen : null;
    }
}
