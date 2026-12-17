// ============================================================
// OutputWindow.cs
// ------------------------------------------------------------
// Show Output (group M, Andy 2026-12-04): a disc's job output in a
// window of its own, the way Remux's Run window shows its tools'
// output. It follows the jobs live, each under its header, for as long
// as the disc keeps its output (JobOutput). A disc marked complete
// starts a new output; a window already open keeps showing the old one.
// It never reads log files; View log opens the disc's log folder for
// those, as Remux's View Log does. A disc with nothing yet this session
// shows a note saying so until its first line arrives.
//
// One window per disc: asking again brings the open one forward.
// New lines are picked up four times a second and added in one go,
// because adding a TextBox line at a time is slow when MakeMKV prints
// thousands of lines (an info run with verbose logging on).
// ============================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace TranscodeTools;

internal sealed class OutputWindow : Window
{
    private static readonly Dictionary<JobOutput, OutputWindow> Open = new();

    private readonly JobOutput _output;
    private readonly TextBox _text;
    private readonly DispatcherTimer _timer;
    private int _shown;   // the number of the next line to add (JobOutput)
    private int _start;   // the number of the first line in the box
    private bool _note;   // the box holds the note, not output

    public static void Show(Window? owner, JobOutput output)
    {
        if (Open.TryGetValue(output, out var existing))
        {
            if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
            existing.Activate();
            return;
        }
        var window = new OutputWindow(output) { Owner = owner };
        Open[output] = window;
        window.Show();
    }

    private OutputWindow(JobOutput output)
    {
        _output = output;
        Title                 = $"Output - {output.Name}";
        Width                 = 900;
        Height                = 500;
        MinWidth              = 400;
        MinHeight             = 200;
        ShowInTaskbar         = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "WindowBg");

        _text = new TextBox
        {
            IsReadOnly                    = true,
            IsReadOnlyCaretVisible        = true,
            // Long lines wrap to the window's width, so a resized window
            // shows a whole line without scrolling sideways (Andy, 2026-12-07).
            TextWrapping                  = TextWrapping.Wrap,
            VerticalScrollBarVisibility   = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            FontFamily                    = new FontFamily("Consolas"),
            FontSize                      = 12,
            BorderThickness               = new Thickness(1),
            Padding                       = new Thickness(6),
            Margin                        = new Thickness(12, 12, 12, 8),
        };
        _text.SetResourceReference(Control.ForegroundProperty,  "ForegroundColor");
        _text.SetResourceReference(Control.BackgroundProperty,  "SurfaceBg");
        _text.SetResourceReference(Control.BorderBrushProperty, "BorderColor");

        // Close, bottom right, styled as the Run window's Close; Esc
        // closes too (Andy, 2026-12-04).
        var close = new Button
        {
            Content             = "Close",
            IsCancel            = true,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin              = new Thickness(12, 0, 12, 12),
        };
        close.SetResourceReference(StyleProperty, "FlatButton");
        close.Click += (_, _) => Close();

        var panel = new DockPanel();
        DockPanel.SetDock(close, Dock.Bottom);
        panel.Children.Add(close);
        panel.Children.Add(_text);
        Content = panel;

        if (output.Count == 0)
        {
            _text.Text = Note(output);
            _note = true;
        }
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => Refresh();
        Loaded += (_, _) =>
        {
            Refresh();
            _timer.Start();
        };
        Closed += (_, _) =>
        {
            _timer.Stop();
            Open.Remove(_output);
        };
    }

    // Says what is true for the disc: whether it has logs from earlier,
    // and, with logging off, that no new ones are written (Andy,
    // 2026-12-04).
    private static string Note(JobOutput output)
    {
        var note = $"Nothing has run for {output.Name} in this session. Output is kept only while the app is open. ";
        note += output.BackupFolder.Length > 0 && RipLog.HasLogs(output.BackupFolder, output.Name)
            ? "Earlier runs are in its logs: right-click the disc → View Log."
            : "No logs were found for this disc.";
        if (!RipLog.Enabled) note += " " + RipLog.DisabledWarning;
        return note;
    }

    private void Refresh()
    {
        var lines = _output.Snapshot(_shown, out var first);
        if (lines.Count == 0) return;
        var atEnd = _note || _text.VerticalOffset + _text.ViewportHeight >= _text.ExtentHeight - 1;
        if (_note)
        {
            _note = false;
            _text.Clear();
        }
        // Past the cap the output drops its oldest lines a batch at a
        // time; the box then starts again from the oldest line kept, so
        // it holds no more than the output does.
        var dropped = _output.Dropped;
        if (dropped > _start)
        {
            lines  = _output.Snapshot(dropped, out first);
            _start = first;
            _text.Clear();
        }
        _text.AppendText(string.Join(Environment.NewLine, lines) + Environment.NewLine);
        _shown = first + lines.Count;
        // Follow new lines only when already at the bottom, so reading
        // further up isn't pulled away.
        if (atEnd) _text.ScrollToEnd();
    }
}
