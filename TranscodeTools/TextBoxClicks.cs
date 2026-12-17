// ============================================================
// TextBoxClicks.cs
// ------------------------------------------------------------
// Three clicks in a text box select the whole line, as elsewhere in
// Windows (Andy, 2026-12-15). WPF selects a word on the second click, but
// acts on the third only in a RichTextBox; every box here is plain text.
//
// The line is the text's own, from one line break to the next, not the
// row clicked on: the output windows wrap, and a copied path or command
// should be whole. In a box of one line that is everything in it. A
// fourth click, or more, keeps the line selected.
//
// Register hooks every TextBox in the app, so no window does it itself.
// ============================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace TranscodeTools;

internal static class TextBoxClicks
{
    private const int LineClicks = 3;

    private static readonly char[] LineBreaks = ['\r', '\n'];

    // Called once at startup.
    public static void Register() =>
        EventManager.RegisterClassHandler(typeof(TextBox), UIElement.PreviewMouseLeftButtonDownEvent,
            new MouseButtonEventHandler(OnPreviewMouseLeftButtonDown));

    // With Shift held a click extends the selection, which WPF does itself.
    private static void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount < LineClicks || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) return;

        var box = (TextBox)sender;
        if (OnScrollBar(e.OriginalSource as DependencyObject, box)) return;

        SelectLine(box, box.GetCharacterIndexFromPoint(e.GetPosition(box), snapToText: true));
        e.Handled = true;
    }

    private static void SelectLine(TextBox box, int index)
    {
        if (index < 0) return;   // an empty box

        var text  = box.Text;
        var start = index == 0 ? 0 : text.LastIndexOf('\n', index - 1) + 1;
        var end   = text.IndexOfAny(LineBreaks, start);
        box.Select(start, (end < 0 ? text.Length : end) - start);
    }

    // Quick clicks on the box's own scroll bar count up the same way.
    private static bool OnScrollBar(DependencyObject? clicked, TextBox box)
    {
        while (clicked is Visual && clicked != box)
        {
            if (clicked is ScrollBar) return true;
            clicked = VisualTreeHelper.GetParent(clicked);
        }
        return false;
    }
}
