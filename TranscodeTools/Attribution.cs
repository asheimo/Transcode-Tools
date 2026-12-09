// ============================================================
// Attribution.cs
// ------------------------------------------------------------
// The credits the lookup sources' terms ask for (Andy, 2026-12-08):
//   TMDB      its logo, less prominent than the app's own name, and the
//             notice "This program uses TMDB and the TMDB APIs but is not
//             endorsed, certified, or otherwise approved by TMDB." (API
//             Terms of Use, section 3)
//   TheTVDB   attribution with a direct link to TheTVDB.com where its
//             data is shown (thetvdb.com/api-information)
// Shown in the About box (AboutDialog) and under Find's pick list
// (FindPickDialog), where the sources' data is seen.
//
// Built in code, like ThemedDialog; colours are resource references so
// they follow a light/dark switch.
// ============================================================

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace TranscodeTools;

internal static class Attribution
{
    public const string TmdbNotice =
        "This program uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB.";

    public const string TvdbCredit = "Metadata provided by TheTVDB";

    // One source's credit, on one line or two: TMDB's logo (a link to its
    // site) with the notice, or TheTVDB's credit with its link.
    public static UIElement For(MatchSource source)
    {
        if (source == MatchSource.Tvdb)
        {
            var line = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap };
            line.SetResourceReference(TextBlock.ForegroundProperty, "SubtleForeground");
            line.Inlines.Add(TvdbCredit + ": ");
            line.Inlines.Add(Link("TheTVDB.com", Lookup.Site(MatchSource.Tvdb)));
            return line;
        }

        var logo = new Image
        {
            Source            = (ImageSource)Application.Current.FindResource("TmdbLogo"),
            Height            = 10,
            Stretch           = Stretch.Uniform,
            Cursor            = System.Windows.Input.Cursors.Hand,
            ToolTip           = Lookup.Site(MatchSource.Tmdb),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin            = new Thickness(0, 0, 0, 4),
        };
        logo.MouseLeftButtonUp += (_, _) => Open(Lookup.Site(MatchSource.Tmdb));

        var notice = new TextBlock { Text = TmdbNotice, FontSize = 12, TextWrapping = TextWrapping.Wrap };
        notice.SetResourceReference(TextBlock.ForegroundProperty, "SubtleForeground");

        var panel = new StackPanel();
        panel.Children.Add(logo);
        panel.Children.Add(notice);
        return panel;
    }

    private static Hyperlink Link(string text, string url)
    {
        var link = new Hyperlink(new Run(text)) { ToolTip = url };
        link.SetResourceReference(TextElement.ForegroundProperty, "AccentColor");
        link.Click += (_, _) => Open(url);
        return link;
    }

    // Opens the site in the default browser. A failure says so; there is
    // nothing else to do about it.
    private static void Open(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            MessageDialog.Show(Application.Current.MainWindow, $"{url} could not be opened:\n{ex.Message}",
                "Open Link", DialogIcon.Warning);
        }
    }
}

// Help -> About: the app's name, then each source's credit.
internal static class AboutDialog
{
    public static void Show(Window owner)
    {
        var name = new TextBlock { Text = "Transcode Tools", FontSize = 20, FontWeight = FontWeights.SemiBold };
        name.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");

        var edition = new TextBlock { Text = "Modern WPF Edition", FontSize = 13, Margin = new Thickness(0, 0, 0, 16) };
        edition.SetResourceReference(TextBlock.ForegroundProperty, "SubtleForeground");

        var content = new StackPanel { MaxWidth = 460 };
        content.Children.Add(name);
        content.Children.Add(edition);
        content.Children.Add(Attribution.For(MatchSource.Tmdb));
        var tvdb = Attribution.For(MatchSource.Tvdb);
        ((FrameworkElement)tvdb).Margin = new Thickness(0, 12, 0, 0);
        content.Children.Add(tvdb);

        var ok = ThemedDialog.MakeButton("OK", accent: true);
        ok.IsDefault = true;
        ok.IsCancel  = true;
        ThemedDialog.Build(owner, "About", content, DialogIcon.Information, ok).ShowDialog();
    }
}
