// ============================================================
// RunOutput.cs
// ------------------------------------------------------------
// The Run window's output, kept and shown the way Rip's output window
// does it (Andy, 2026-12-16): lines go into memory from any thread and
// the box picks them up four times a second in one go, so a tool that
// prints thousands of lines can't freeze the window. JobOutput holds
// them and drops the oldest past its limit; the log file keeps them all.
//
// Unlike a disc's output it has a progress line: the last line, which
// each update replaces (ffmpeg's frame=, mkvmerge's Progress:,
// robocopy's percentage, and the verbose-logging ticker).
// ============================================================

using System.Text;
using System.Windows.Controls;
using System.Windows.Threading;

namespace TranscodeTools;

internal sealed class RunOutput
{
    private readonly TextBox _box;
    private readonly DispatcherTimer _timer;

    private readonly object _gate = new();
    private JobOutput _lines = NewLines();
    private string? _progress;

    // What the box holds. UI thread only.
    private int _shown;             // the number of the next line to add (JobOutput)
    private int _start;             // the number of the first line in the box
    private int _length;            // characters in the box
    private string? _shownProgress; // the progress line at its end

    public RunOutput(TextBox box)
    {
        _box = box;
        _box.IsUndoEnabled = false;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
    }

    private static JobOutput NewLines() => new("Run", "");

    public bool IsEmpty { get { lock (_gate) return _lines.Count == 0 && _progress == null; } }

    // Adds a line after the progress line, which then stays as it last was.
    public void Add(string line)
    {
        lock (_gate)
        {
            if (_progress != null) _lines.Add(_progress);
            _progress = null;
            _lines.Add(line);
        }
    }

    // Adds a line above the progress line, which keeps updating: for what
    // happens beside the running tool (a folder's move).
    public void AddAboveProgress(string line)
    {
        lock (_gate) _lines.Add(line);
    }

    // Sets the progress line; null takes it away.
    public void SetProgress(string? line)
    {
        lock (_gate) _progress = line;
    }

    public void Clear()
    {
        lock (_gate)
        {
            _lines    = NewLines();
            _progress = null;
        }
        _shown = _start = 0;
        EmptyBox();
    }

    // The window is closing.
    public void Stop() => _timer.Stop();

    private void EmptyBox()
    {
        _box.Clear();
        _length        = 0;
        _shownProgress = null;
    }

    private void Refresh()
    {
        List<string> lines;
        int first;
        bool restart;
        string? progress;
        lock (_gate)
        {
            // Past the limit the oldest lines are dropped a batch at a time;
            // the box then starts again from the oldest line kept.
            restart  = _lines.Dropped > _start;
            lines    = _lines.Snapshot(restart ? _lines.Dropped : _shown, out first);
            progress = _progress;
        }
        if (lines.Count == 0 && progress == _shownProgress) return;

        // Follow new lines only when already at the bottom, so reading
        // further up isn't pulled away.
        var atEnd          = _box.VerticalOffset + _box.ViewportHeight >= _box.ExtentHeight - 1;
        var offset         = _box.VerticalOffset;
        var selectionStart = _box.SelectionStart;
        var selectionEnd   = selectionStart + _box.SelectionLength;

        if (restart)
        {
            EmptyBox();
            _start = first;
        }

        var text = new StringBuilder();
        foreach (var line in lines) text.Append(line).Append(Environment.NewLine);
        text.Append(progress);

        // The new text takes the place of the progress line shown.
        var keep = _length - (_shownProgress?.Length ?? 0);
        _box.Select(keep, _length - keep);
        _box.SelectedText = text.ToString();

        _length        = keep + text.Length;
        _shown         = first + lines.Count;
        _shownProgress = progress;

        // Text selected to copy stays selected, unless it was dropped.
        if (restart) selectionStart = selectionEnd = _length;
        selectionStart = Math.Min(selectionStart, _length);
        _box.Select(selectionStart, Math.Min(selectionEnd, _length) - selectionStart);

        if (atEnd) _box.ScrollToEnd();
        else _box.ScrollToVerticalOffset(offset);
    }
}
