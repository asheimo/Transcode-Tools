// ============================================================
// ConfirmDialog.cs
// ------------------------------------------------------------
// A themed question whose buttons read Confirm (or another label the
// caller gives, naming what it does: "Overwrite", "Save") and Cancel.
// MessageBox can only label its buttons Yes/No or OK/Cancel.
// Every question carries the question-mark icon (Andy, 2026-12-01).
// Laid out by ThemedDialog, shared with MessageDialog.
// ============================================================

using System.Windows;

namespace TranscodeTools;

internal static class ConfirmDialog
{
    // True when Confirm is clicked; false for Cancel, Esc or closing.
    // cancelIsDefault: Enter clicks Cancel rather than Confirm, and Cancel
    // takes the accent colour, since the accented button reads as the
    // default (Andy, 2026-11-29). Used on the boxes asked before a job
    // runs or overwrites.
    // cancelLabel: for a question with two real answers; Esc and closing
    // the box give this one.
    public static bool Show(Window? owner, string message, string title, string confirmLabel = "Confirm",
                            bool cancelIsDefault = false, string cancelLabel = "Cancel")
    {
        // IsCancel closes the dialog with no result on click or Esc.
        var cancel  = ThemedDialog.MakeButton(cancelLabel, accent: cancelIsDefault);
        cancel.IsCancel  = true;
        cancel.IsDefault = cancelIsDefault;

        var confirm = ThemedDialog.MakeButton(confirmLabel, accent: !cancelIsDefault);
        confirm.IsDefault = !cancelIsDefault;

        var win = ThemedDialog.Build(owner, title, message, DialogIcon.Question, cancel, confirm);
        confirm.Click += (_, _) => win.DialogResult = true;
        return win.ShowDialog() == true;
    }
}
