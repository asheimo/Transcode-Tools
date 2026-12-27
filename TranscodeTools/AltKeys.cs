// ============================================================
// AltKeys.cs
// ------------------------------------------------------------
// A view's Alt+letter keys. Each one clicks its button, or does what it
// is given for a control that isn't one, and holding Alt for a moment
// shows the letter in a small box on each control it would work on right
// now, as Office does (Andy, 2026-12-27).
//
// The keys work wherever the focus is in the view's window, while the
// view is showing. A greyed or hidden control has no box and its key does
// nothing.
//
// The short wait keeps the boxes from flashing on every Alt+Tab. They go
// when Alt is let go, another key is pressed, or the window is left. Once
// they have shown, or one of the letters was used, letting go of Alt
// doesn't open the menu bar; a quick tap of Alt still does.
//
// The letters are read as keys here rather than made WPF access keys
// ("_Find"), because WPF also takes an access key as the plain letter
// outside a text box.
//
// Rip mode uses it (RipView). Another view gets the same by making one
// with its own controls.
// ============================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace TranscodeTools;

// `Press` is what the key does; null clicks the target, a button. `When`
// is a further condition, for a target whose meaning changes; null for
// none.
public sealed record AltKey(Key Key, FrameworkElement Target, Action? Press = null, Func<bool>? When = null)
{
    public bool Works => Target.IsVisible && Target.IsEnabled && When?.Invoke() != false;

    public void Run()
    {
        if (Press != null) Press();
        else               Target.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }
}

public sealed class AltKeys
{
    private static readonly TimeSpan HoldTime = TimeSpan.FromMilliseconds(400);

    private readonly FrameworkElement _view;
    private readonly IReadOnlyList<AltKey> _keys;
    private readonly DispatcherTimer _hold = new() { Interval = HoldTime };
    private readonly List<Popup> _boxes = new();
    private Window? _window;

    // Whether Alt is down, and whether that press has been used, for the
    // boxes or a letter, so its release is kept from the menu bar.
    private bool _altDown;
    private bool _altUsed;

    public AltKeys(FrameworkElement view, params AltKey[] keys)
    {
        _view = view;
        _keys = keys;
        _hold.Tick            += (_, _) => ShowBoxes();
        view.Loaded           += (_, _) => Attach(Window.GetWindow(view));
        view.Unloaded         += (_, _) => Attach(null);
        view.IsVisibleChanged += (_, _) => HideBoxes();
    }

    // Listens on the window, so the keys also work from its menu bar and
    // mode buttons, which are outside the view. KeyDown and KeyUp, not
    // their Preview events: WPF decides from the former whether letting go
    // of Alt opens the menu bar, and never raises them for a key a Preview
    // handler took, so it went on seeing Alt pressed alone (BB-T1).
    private void Attach(Window? window)
    {
        HideBoxes();
        if (_window != null)
        {
            _window.RemoveHandler(UIElement.KeyDownEvent, new KeyEventHandler(Window_KeyDown));
            _window.KeyUp       -= Window_KeyUp;
            _window.Deactivated -= Window_Deactivated;
        }
        _window = window;
        if (_window != null)
        {
            _window.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(Window_KeyDown), handledEventsToo: true);
            _window.KeyUp       += Window_KeyUp;
            _window.Deactivated += Window_Deactivated;
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (!_view.IsVisible) return;

        if (IsAlt(e))
        {
            if (_altDown) return;   // held: the key repeats
            _altDown = true;
            _altUsed = false;
            if (Keyboard.Modifiers == ModifierKeys.Alt) _hold.Start();
            return;
        }

        HideBoxes();
        if (e.Handled || e.Key != Key.System || Keyboard.Modifiers != ModifierKeys.Alt) return;
        if (_keys.FirstOrDefault(k => k.Key == e.SystemKey) is not { } key) return;

        // Run once this key press is over, since a click can open a box that
        // waits for an answer.
        e.Handled = true;
        _altUsed  = true;
        if (!e.IsRepeat && key.Works)
            _view.Dispatcher.BeginInvoke(key.Run);
    }

    // Handled, the release of Alt doesn't open the menu bar.
    private void Window_KeyUp(object sender, KeyEventArgs e)
    {
        if (!IsAlt(e)) return;
        if (_altUsed) e.Handled = true;
        _altDown = false;
        _altUsed = false;
        HideBoxes();
    }

    // The release of Alt goes to the window that took over.
    private void Window_Deactivated(object? sender, EventArgs e)
    {
        _altDown = false;
        _altUsed = false;
        HideBoxes();
    }

    // Alt alone arrives as a system key, but its release after another key
    // arrives as itself.
    private static bool IsAlt(KeyEventArgs e) =>
        (e.Key == Key.System ? e.SystemKey : e.Key) is Key.LeftAlt or Key.RightAlt;

    private void ShowBoxes()
    {
        _hold.Stop();
        foreach (var key in _keys.Where(k => k.Works))
        {
            var box = LetterBox(key);
            _boxes.Add(box);
            box.IsOpen = true;
            _altUsed   = true;
        }
    }

    private void HideBoxes()
    {
        _hold.Stop();
        foreach (var box in _boxes) box.IsOpen = false;
        _boxes.Clear();
    }

    // The letter, centred on a button's bottom edge, or on the top edge of
    // a larger control.
    private static Popup LetterBox(AltKey key)
    {
        var onButton = key.Target is ButtonBase;
        var text = new TextBlock { Text = key.Key.ToString(), FontSize = 12, FontWeight = FontWeights.SemiBold };
        text.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundColor");

        var border = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius    = new CornerRadius(3),
            Padding         = new Thickness(6, 1, 6, 1),
            Child           = text,
        };
        border.SetResourceReference(Border.BackgroundProperty,  "SurfaceBg");
        border.SetResourceReference(Border.BorderBrushProperty, "AccentColor");

        return new Popup
        {
            PlacementTarget    = key.Target,
            Placement          = PlacementMode.Custom,
            AllowsTransparency = true,
            IsHitTestVisible   = false,
            Child              = border,
            CustomPopupPlacementCallback = (box, target, _) => new[]
            {
                new CustomPopupPlacement(
                    new Point((target.Width - box.Width) / 2, (onButton ? target.Height : 0) - box.Height / 2),
                    PopupPrimaryAxis.None),
            },
        };
    }
}
