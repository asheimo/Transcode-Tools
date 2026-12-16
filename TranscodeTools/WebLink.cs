// ============================================================
// WebLink.cs
// ------------------------------------------------------------
// Opens a site in the default browser. A failure says so; there is
// nothing else to do about it.
// ============================================================

using System.ComponentModel;
using System.Diagnostics;
using System.Windows;

namespace TranscodeTools;

internal static class WebLink
{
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
