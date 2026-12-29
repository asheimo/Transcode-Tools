// ============================================================
// PlayWindow.xaml.cs
// ------------------------------------------------------------
// The Play button's window (Andy, 2026-12-15; it took MPV's place). Plays
// a file on the app's own VLC, with every audio and subtitle track in the
// file to choose from. One window: Play on another file reuses it, and it
// stays open beside the main window, so tracks can be ticked while it
// plays. It closes when the file ends (Andy, 2026-12-28). Closing it lets
// go of the file.
//
// For a joined or split title in Remux it also has buttons that cut there
// (PlayCut): Cut everything before and after for a part, Start this file here
// and Split here for a new file. A cut can only fall on some pictures; the Cut
// point buttons pause and go from one of those to the next. It plays a join's
// preview too (JoinCuts), deleting it when it lets go of it.
//
// Keys: Space plays and pauses, Left and Right skip 10 seconds, Ctrl+Left and
// Ctrl+Right go to the cut points, Esc closes.
//
// The window asks VLC how things stand four times a second rather than
// following its events, which come on VLC's own threads and can come very
// fast (DiscPlayer). VLC is stopped on a worker thread: stopping closes
// the video window, which the UI thread owns, so a stop on the UI thread
// can wait on itself for ever (DiscPlayer.CloseAsync).
// ============================================================

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using LibVLCSharp.Shared;
using LibVLCSharp.Shared.Structures;

namespace TranscodeTools;

// A button that cuts the file at the picture showing. Forward: pressed away
// from a cut point it takes the next one, not the last. Cut gets the cut point
// in seconds and returns what to tell the user.
public sealed record PlayCut(string Label, string Tip, bool Forward, Func<double, string> Cut);

public partial class PlayWindow : Window
{
    // A line in the Audio or Subtitles box. Id is VLC's; NoTrack is off.
    private sealed record Track(int Id, string Label);

    private const int NoTrack = -1;
    private static readonly TimeSpan Skip = TimeSpan.FromSeconds(10);

    private static PlayWindow? _open;
    private static Task _closing = Task.CompletedTask;
    private static int _volume = 100;   // kept from one window to the next

    private readonly LibVLC _vlc;
    private readonly MediaPlayer _player;
    private readonly DispatcherTimer _timer;
    private readonly HashSet<ComboBox> _chosen = new();   // the boxes the user has chosen in, for this file

    private string _path;
    private IReadOnlyList<PlayCut> _cuts;   // none for an ordinary file
    private double _start;       // where it opens, in seconds
    private bool _isPreview;
    private double? _cutPoint;   // the cut point showing, in seconds, until it plays or moves on
    private bool _stepping;
    private int  _ticket;        // the latest file asked for
    private Task _stopping = Task.CompletedTask;
    private bool _volumeSet;     // VLC has been given the volume for this file
    private bool _showing;       // the controls are being set from VLC, not by the user
    private bool _dragging;
    private bool _released;

    public static bool IsOpen => _open != null || !_closing.IsCompleted;

    // Plays the file, in the open window when there is one. start: in seconds.
    public static void Play(Window owner, string path, IReadOnlyList<PlayCut>? cuts = null, double start = 0,
                            bool isPreview = false)
    {
        cuts ??= [];
        if (_open is { } window)
        {
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
            App.Forget(window.OpenAsync(path, cuts, start, isPreview));
            return;
        }

        try
        {
            VlcStart.Prepare();
            _open = new PlayWindow(path, cuts, start, isPreview) { Owner = owner };
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or VLCException)
        {
            MessageDialog.Show(owner, $"The player could not start: {ex.Message}", "Play", DialogIcon.Warning);
            return;
        }
        _open.Show();
    }

    // Closes the window, if it is open, and returns once VLC has let go.
    // The main window waits for it before it closes.
    public static Task CloseOpenAsync()
    {
        _open?.Release();
        return _closing;
    }

    private PlayWindow(string path, IReadOnlyList<PlayCut> cuts, double start, bool isPreview)
    {
        InitializeComponent();
        (_path, _cuts, _start, _isPreview) = (path, cuts, start, isPreview);
        VolumeBar.Value = _volume;

        // Only the file's own tracks: no subtitle files lying beside it.
        _vlc    = new LibVLC("--no-video-title-show", "--no-sub-autodetect-file");
        _player = new MediaPlayer(_vlc) { EnableMouseInput = false, EnableKeyInput = false };
        _timer  = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => ShowState();
    }

    // The video view has its window only once it is loaded; a player given to
    // it before that would open a window of VLC's own.
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Video.MediaPlayer = _player;
        App.Forget(OpenAsync(_path, _cuts, _start, _isPreview));
    }

    private async Task OpenAsync(string path, IReadOnlyList<PlayCut> cuts, double start, bool isPreview)
    {
        var ticket     = ++_ticket;
        var hadPreview = _isPreview && !isPreview;
        (_path, _cuts, _start, _isPreview) = (path, cuts, start, isPreview);
        CutPanel.Visibility = cuts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        CutButtons.ItemsSource = cuts;
        CutText.Text        = "";
        _cutPoint           = null;
        Title = $"Play - {Path.GetFileName(path)}";
        _timer.Stop();

        await StopAsync();
        if (hadPreview) DeletePreview();
        if (ticket != _ticket) return;   // another file, or the window closing, since

        _volumeSet = false;
        _chosen.Clear();
        MessageText.Text = "";
        using (var media = new Media(_vlc, path, FromType.FromPath))
        {
            // A little before the picture's own time, as in StepAsync.
            if (start > 0)
                media.AddOption(string.Create(CultureInfo.InvariantCulture, $":start-time={Math.Max(0, start - 0.005):0.###}"));
            _player.Play(media);
        }
        _timer.Start();
        ShowState();
    }

    // One stop after another, so a late one can't end the file after it.
    private Task StopAsync()
    {
        return _stopping = StopAfter(_stopping);

        async Task StopAfter(Task earlier)
        {
            await earlier;
            await Task.Run(_player.Stop);
        }
    }

    // ── What VLC says ────────────────────────────────────────────────

    private void ShowState()
    {
        _showing = true;
        try
        {
            var state = _player.State;
            if (state == VLCState.Ended)
            {
                Close();
                return;
            }
            if (state == VLCState.Error)
                MessageText.Text = $"VLC could not play {Path.GetFileName(_path)}.";
            PlayButton.Content = IsRunning(state) ? "Pause" : "Play";

            var length = Math.Max(0, _player.Length);
            LengthText.Text = Clock(length);
            SeekBar.Maximum = Math.Max(1, length);
            if (!_dragging)
            {
                SeekBar.Value = Math.Clamp(_player.Time, 0, length);
                TimeText.Text = Clock((long)SeekBar.Value);
            }

            ShowTracks(AudioBox, _player.AudioTrackDescription, _player.AudioTrack, offLabel: null);
            ShowTracks(SubtitleBox, _player.SpuDescription, _player.Spu, offLabel: "Off");

            // VLC has no sound output to set before the audio is open.
            if (!_volumeSet && _player.AudioTrack != NoTrack)
            {
                _player.Volume = _volume;
                _volumeSet = true;
            }

            // VLC opens its video window at the video's own size (RipView.OnPlayerStarted).
            VideoWindow.FillParent(_player.Hwnd);
        }
        finally
        {
            _showing = false;
        }
    }

    private static bool IsRunning(VLCState state) =>
        state is VLCState.Opening or VLCState.Buffering or VLCState.Playing;

    // Fills the box when VLC's list has changed: VLC finds the tracks one by
    // one as the file opens. VLC's own choice is shown until the user makes
    // one. Tracks are numbered in the file's order, as the main window lists
    // them. Without `offLabel`, no track is not offered.
    private void ShowTracks(ComboBox box, TrackDescription[] found, int current, string? offLabel)
    {
        var number = 0;
        var tracks = found
            .Where(t => t.Id != NoTrack || offLabel != null)
            .Select(t => new Track(t.Id, t.Id == NoTrack ? offLabel! : $"{++number}: {t.Name}"))
            .ToList();
        var changed = box.ItemsSource is not List<Track> shown || !shown.SequenceEqual(tracks);
        if (changed)
        {
            box.ItemsSource = tracks;
            box.IsEnabled   = tracks.Any(t => t.Id != NoTrack);
        }
        if (changed || !_chosen.Contains(box))
            box.SelectedItem = tracks.FirstOrDefault(t => t.Id == current);
    }

    private static string Clock(long milliseconds) =>
        TimeSpan.FromMilliseconds(milliseconds).ToString(@"h\:mm\:ss");

    // ── The controls ─────────────────────────────────────────────────

    private void PlayButton_Click(object sender, RoutedEventArgs e) => TogglePlay();

    // A file that failed is opened again from the start.
    private void TogglePlay()
    {
        _cutPoint = null;
        var state = _player.State;
        if (state is VLCState.Stopped or VLCState.Error)
            App.Forget(OpenAsync(_path, _cuts, _start, _isPreview));
        else
            _player.SetPause(IsRunning(state));
    }

    private void AudioBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_showing || AudioBox.SelectedItem is not Track track) return;
        _chosen.Add(AudioBox);
        _player.SetAudioTrack(track.Id);
    }

    private void SubtitleBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_showing || SubtitleBox.SelectedItem is not Track track) return;
        _chosen.Add(SubtitleBox);
        _player.SetSpu(track.Id);
    }

    private void VolumeBar_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_player == null) return;   // set while the window is being made
        _volume = (int)e.NewValue;
        _player.Volume = _volume;
    }

    // A click on the bar seeks at once; a drag seeks when it is let go, with
    // the time following it meanwhile.
    private void SeekBar_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_showing || _player == null) return;
        TimeText.Text = Clock((long)e.NewValue);
        if (!_dragging) SeekTo((long)e.NewValue);
    }

    private void SeekBar_DragStarted(object sender, DragStartedEventArgs e) => _dragging = true;

    private void SeekBar_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        _dragging = false;
        SeekTo((long)SeekBar.Value);
    }

    private void SeekTo(long milliseconds)
    {
        _cutPoint = null;
        if (_player.IsSeekable) _player.Time = Math.Clamp(milliseconds, 0, Math.Max(0, _player.Length));
    }

    private void Cut_Click(object sender, RoutedEventArgs e) =>
        App.Forget(CutAsync((PlayCut)((FrameworkElement)sender).DataContext));

    private async Task CutAsync(PlayCut cut)
    {
        if (_stepping) return;

        // Away from a cut point, the one that leaves nothing of what is being
        // cut: the next for a start, the last for an end. VLC's own time can be
        // a quarter of a second behind its picture, so the nearest one could
        // keep some (Andy, 2026-12-28). The picture moves to it, to show where
        // the cut is.
        if (_cutPoint == null) await StepAsync(cut.Forward, orStay: true);
        if (_cutPoint is not { } at || !_cuts.Contains(cut)) return;

        CutText.Text = cut.Cut(at);
    }

    private void PreviousCutPoint_Click(object sender, RoutedEventArgs e) => App.Forget(StepAsync(forward: false));

    private void NextCutPoint_Click(object sender, RoutedEventArgs e) => App.Forget(StepAsync(forward: true));

    // Pauses on the next picture a cut can fall on, or the one before. orStay:
    // the one showing counts too.
    private async Task StepAsync(bool forward, bool orStay = false)
    {
        if (_cuts.Count == 0 || _stepping || _player.Time < 0) return;
        _stepping = true;
        try
        {
            var ticket = _ticket;
            _player.SetPause(true);
            var point = await JoinCuts.NextStartPointAsync(_path, _cutPoint ?? _player.Time / 1000.0, forward, orStay);
            if (point is not { } at || ticket != _ticket) return;
            // VLC shows the first picture at or after the time, so a little
            // before this one's own is safe from rounding.
            _player.Time = Math.Max(0, (long)(at * 1000) - 5);
            _cutPoint    = at;
            CutText.Text = "";
        }
        catch (Exception ex)
        {
            // FfprobeService reports a failed probe as a plain Exception.
            CutText.Text = $"The cut points could not be read: {ex.Message}";
        }
        finally
        {
            _stepping = false;
        }
    }

    private static void DeletePreview()
    {
        try
        {
            JoinCuts.DeletePreview();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Still in use; the next preview clears the folder.
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // An open list has the keys.
        if (AudioBox.IsDropDownOpen || SubtitleBox.IsDropDownOpen) return;

        var ctrl = Keyboard.Modifiers == ModifierKeys.Control;
        switch (e.Key)
        {
            case Key.Left  when ctrl: App.Forget(StepAsync(forward: false)); break;
            case Key.Right when ctrl: App.Forget(StepAsync(forward: true)); break;
            case Key.Space:  TogglePlay(); break;
            case Key.Left:   SeekTo(_player.Time - (long)Skip.TotalMilliseconds); break;
            case Key.Right:  SeekTo(_player.Time + (long)Skip.TotalMilliseconds); break;
            case Key.Escape: Close(); break;
            default: return;
        }
        e.Handled = true;
    }

    // The click lands on the view's own see-through window, so this one takes
    // the keys back.
    private void Video_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Activate();
        Focus();
    }

    // ── Closing ──────────────────────────────────────────────────────

    // The first close is put off until VLC has stopped.
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (_released) return;
        e.Cancel = true;
        Release();
    }

    private void Release()
    {
        if (_open != this) return;   // already on its way
        _open    = null;
        _closing = ReleaseAsync();
    }

    private async Task ReleaseAsync()
    {
        _ticket++;
        _timer.Stop();
        await Dispatcher.Yield();   // a window can't be hidden from inside its own Closing
        Hide();
        await StopAsync();
        Video.MediaPlayer = null;
        _player.Dispose();
        _vlc.Dispose();
        if (_isPreview) DeletePreview();
        _released = true;
        Close();
    }
}
