// ============================================================
// MessageDialog.cs
// ------------------------------------------------------------
// A themed message with one OK button, in place of MessageBox's
// stock Windows look (Andy, 2026-12-01: Rip mode's boxes in the app's
// look), with Windows' own information, warning or error icon. Laid out
// by ThemedDialog, shared with ConfirmDialog.
// ============================================================

using System.Windows;

namespace TranscodeTools;

internal static class MessageDialog
{
    // Returns once OK, Enter, Esc or the close button dismisses it.
    public static void Show(Window? owner, string message, string title, DialogIcon icon)
    {
        var ok = ThemedDialog.MakeButton("OK", accent: true);
        ok.IsDefault = true;
        ok.IsCancel  = true;
        ThemedDialog.Build(owner, title, message, icon, ok).ShowDialog();
    }
}
