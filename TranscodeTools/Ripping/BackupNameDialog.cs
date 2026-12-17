// ============================================================
// BackupNameDialog.cs
// ------------------------------------------------------------
// The two boxes Backup shows when a disc's name is already used (Andy,
// 2026-12-15, plan item 8). Discs can share a label, so besides Cancel
// and Overwrite the first box offers Rename, which opens the second: the
// disc's own name, typed. A name nothing uses shows neither box.
//
// Laid out by ThemedDialog, like the other boxes.
// ============================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TranscodeTools;

internal enum NameTakenChoice { Cancel, Rename, Overwrite }

internal static class BackupNameDialog
{
    private const int MaxNameLength = 100;

    // `message` says how the name is used. Without `offerOverwrite` (a
    // backup still being made) only Cancel and Rename show. Cancel is the
    // default, as on every box asked before something is overwritten.
    public static NameTakenChoice AskTaken(Window? owner, string message, bool offerOverwrite)
    {
        var choice = NameTakenChoice.Cancel;

        var cancel = ThemedDialog.MakeButton("Cancel", accent: true);
        cancel.IsCancel  = true;
        cancel.IsDefault = true;
        var rename    = ThemedDialog.MakeButton("Rename", accent: false);
        var overwrite = ThemedDialog.MakeButton("Overwrite", accent: false);

        var buttons = offerOverwrite ? new[] { cancel, rename, overwrite } : new[] { cancel, rename };
        var win     = ThemedDialog.Build(owner, "Backup", message, DialogIcon.Question, buttons);
        void Choose(NameTakenChoice chosen)
        {
            choice           = chosen;
            win.DialogResult = true;
        }
        rename.Click    += (_, _) => Choose(NameTakenChoice.Rename);
        overwrite.Click += (_, _) => Choose(NameTakenChoice.Overwrite);

        win.ShowDialog();
        return choice;
    }

    // The name typed, starting from `name`; null for Cancel. One that can't
    // be a file name is refused with the reason and the box stays.
    public static string? AskName(Window? owner, string name)
    {
        var text = new TextBlock { Text = "Name this disc:", FontSize = 13, Margin = new Thickness(0, 0, 0, 6) };
        text.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");
        var box = new TextBox { Text = name, MaxLength = MaxNameLength, Padding = new Thickness(4, 3, 4, 3) };

        var content = new StackPanel { Width = 360 };
        content.Children.Add(text);
        content.Children.Add(box);

        var cancel = ThemedDialog.MakeButton("Cancel", accent: false);
        cancel.IsCancel = true;
        var backup = ThemedDialog.MakeButton("Backup", accent: true);
        backup.IsDefault = true;

        var win   = ThemedDialog.Build(owner, "Backup", content, DialogIcon.Question, cancel, backup);
        var typed = "";
        backup.Click += (_, _) =>
        {
            typed = DiscStore.CleanName(box.Text);
            if (DiscStore.NameProblem(typed) is not { } problem)
            {
                win.DialogResult = true;
                return;
            }
            MessageDialog.Show(win, problem, "Backup", DialogIcon.Warning);
            box.Focus();
        };
        win.Loaded += (_, _) =>
        {
            Keyboard.Focus(box);
            box.SelectAll();
        };
        return win.ShowDialog() == true ? typed : null;
    }
}
