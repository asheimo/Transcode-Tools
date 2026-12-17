// ============================================================
// MessageDialog.cs
// ------------------------------------------------------------
// A themed message with one OK button, in place of MessageBox's
// stock Windows look (Andy, 2026-12-01: Rip mode's boxes in the app's
// look), with Windows' own information, warning or error icon. Laid out
// by ThemedDialog, shared with ConfirmDialog.
// ============================================================

using System.Windows;
using System.Windows.Controls;

namespace TranscodeTools;

internal static class MessageDialog
{
    // Returns once OK, Enter, Esc or the close button dismisses it.
    // moreInfoUrl: a "More information" link under the message.
    public static void Show(Window? owner, string message, string title, DialogIcon icon, string? moreInfoUrl = null)
    {
        var ok = ThemedDialog.MakeButton("OK", accent: true);
        ok.IsDefault = true;
        ok.IsCancel  = true;

        var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(ThemedDialog.MessageText(message));
        if (moreInfoUrl != null)
            content.Children.Add(new TextBlock(WebLink.Make("More information", moreInfoUrl))
            {
                FontSize = 13,
                Margin   = new Thickness(0, 10, 0, 0),
            });
        ThemedDialog.Build(owner, title, content, icon, ok).ShowDialog();
    }
}
