// ============================================================
// WebLink.cs
// ------------------------------------------------------------
// Opens a site in the default browser. A failure says so; there is
// nothing else to do about it.
// ============================================================

using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Documents;

namespace TranscodeTools;

internal static class WebLink
{
    // The user guide: the wiki on GitHub. LookupKeys is its page on getting
    // a TMDB or TheTVDB key.
    public const string UserGuide  = "https://github.com/asheimo/Transcode-Tools/wiki";
    public const string LookupKeys = UserGuide + "/02c-Lookup-Keys";

    // A link in the app's accent colour, its address on hover.
    public static Hyperlink Make(string text, string url)
    {
        var link = new Hyperlink(new Run(text)) { ToolTip = url };
        link.SetResourceReference(TextElement.ForegroundProperty, "AccentColor");
        link.Click += (_, _) => Open(url);
        return link;
    }

    public static void Open(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Win32Exception ex)
        {
            MessageDialog.Show(Application.Current.MainWindow, $"{url} could not be opened:\n{ex.Message}",
                "Open Link", DialogIcon.Warning);
        }
    }
}
