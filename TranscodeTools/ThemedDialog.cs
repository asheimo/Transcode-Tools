// ============================================================
// ThemedDialog.cs
// ------------------------------------------------------------
// The layout shared by the app-styled boxes, ConfirmDialog and
// MessageDialog: an icon and the message side by side, the buttons
// right-aligned below. One builder keeps the two boxes from drifting
// apart in look.
//
// UseArrowKeys is also used by the app's other boxes, which lay
// themselves out: Find's, Apply's Did You Mean, and Remux's.
//
// The icons are Windows' own, the ones MessageBox shows (Andy,
// 2026-12-01: the boxes looked wrong without icons; Windows' icons
// over flat ones). LoadIcon hands out shared system icons, so they
// are never destroyed here.
//
// Built in code, like MainWindow's rename dialog. Controls made in
// code miss implicit styles, so colours and button styles are set
// as resource references, which also follow a light/dark switch.
// ============================================================

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace TranscodeTools;

// The icon beside a box's message: MessageBox's own four, or none.
internal enum DialogIcon
{
    None,
    Information,
    Warning,
    Error,
    Question,
}

internal static class ThemedDialog
{
    [DllImport("user32.dll")]
    private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

    // The stock icon ids (IDI_*) MessageBox uses.
    private const int IDI_HAND        = 32513;   // error
    private const int IDI_QUESTION    = 32514;
    private const int IDI_EXCLAMATION = 32515;   // warning
    private const int IDI_ASTERISK    = 32516;   // information

    // A dialog window holding the icon, the message and the buttons, left to
    // right in the order given. Owned by `owner` when there is one, so it
    // opens centred on the app and stays above it.
    public static Window Build(Window? owner, string title, string message, DialogIcon icon, params Button[] buttons)
    {
        return Build(owner, title, MessageText(message), icon, buttons);
    }

    // A box's message.
    public static TextBlock MessageText(string message)
    {
        var text = new TextBlock
        {
            Text              = message,
            FontSize          = 13,
            TextWrapping      = TextWrapping.Wrap,
            MaxWidth          = 460,
            VerticalAlignment = VerticalAlignment.Center,
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");
        return text;
    }

    // The same layout with any content in the message's place: the About
    // box's name, credits and links.
    public static Window Build(Window? owner, string title, UIElement content, DialogIcon icon, params Button[] buttons)
    {
        var win = new Window
        {
            Title                 = title,
            Owner                 = owner,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            SizeToContent         = SizeToContent.WidthAndHeight,
            ResizeMode            = ResizeMode.NoResize,
            ShowInTaskbar         = false,
            MinWidth              = 340,
        };
        win.SetResourceReference(Control.BackgroundProperty, "WindowBg");

        var body = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
        if (IconImage(icon) is { } image)
        {
            body.Children.Add(new Image
            {
                Source            = image,
                Width             = 32,
                Height            = 32,
                Margin            = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Top,
            });
        }
        body.Children.Add(content);

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        for (int i = 0; i < buttons.Length; i++)
        {
            if (i > 0) buttons[i].Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(buttons[i]);
        }

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(body);
        panel.Children.Add(row);
        win.Content = panel;
        UseArrowKeys(win, startOnButtons: true, buttons);
        return win;
    }

    // Left and Right move between a box's buttons, stopping at the ends, and
    // the accent colour goes with them (Andy, 2026-12-27): the accented
    // button is always the one Enter clicks. That is the button with the
    // focus or, while the focus is elsewhere in the box, the default one.
    // startOnButtons: the box opens on its default button; false for a box
    // that opens on its list or text box.
    public static void UseArrowKeys(Window win, bool startOnButtons, params Button[] buttons)
    {
        var start    = buttons.FirstOrDefault(b => b.IsDefault) ?? buttons[0];
        var accented = start;

        void Accent(Button button)
        {
            if (button == accented) return;
            accented.SetResourceReference(FrameworkElement.StyleProperty, "FlatButton");
            button.SetResourceReference(FrameworkElement.StyleProperty, "AccentButton");
            accented = button;
        }

        win.GotKeyboardFocus += (_, e) =>
            Accent(e.NewFocus is Button button && buttons.Contains(button) ? button : start);

        for (int i = 0; i < buttons.Length; i++)
        {
            int at = i;
            buttons[i].FocusVisualStyle = null;   // the accent shows the focus
            buttons[i].PreviewKeyDown += (_, e) =>
            {
                if (e.Key is not (Key.Left or Key.Right)) return;
                var to = at + (e.Key == Key.Right ? 1 : -1);
                if (to >= 0 && to < buttons.Length) buttons[to].Focus();
                e.Handled = true;
            };
        }

        if (startOnButtons) win.Loaded += (_, _) => start.Focus();
    }

    // A button in the app's style. The accented one reads as the default
    // (Andy, 2026-11-29), so it goes on the button Enter clicks.
    public static Button MakeButton(string label, bool accent)
    {
        var button = new Button { Content = label, MinWidth = 80, Padding = new Thickness(10, 0, 10, 0) };
        button.SetResourceReference(FrameworkElement.StyleProperty, accent ? "AccentButton" : "FlatButton");
        return button;
    }

    private static BitmapSource? IconImage(DialogIcon icon)
    {
        int id = icon switch
        {
            DialogIcon.Information => IDI_ASTERISK,
            DialogIcon.Warning     => IDI_EXCLAMATION,
            DialogIcon.Error       => IDI_HAND,
            DialogIcon.Question    => IDI_QUESTION,
            _                      => 0,
        };
        if (id == 0) return null;

        var handle = LoadIcon(IntPtr.Zero, id);
        return handle == IntPtr.Zero
            ? null
            : Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
    }
}
