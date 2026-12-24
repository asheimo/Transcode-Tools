// ============================================================
// MakeMkvSession.cs
// ------------------------------------------------------------
// A backup opened once in MakeMKV, whose titles are then saved one
// after another (plan item 11, Andy 2026-12-15). The command line can't
// do this: each `makemkvcon mkv` run opens the whole backup again, and on
// a DVD the "Decrypting data" step of that takes about half a minute a
// title. MakeMKV's own window has no such wait, because it keeps one
// makemkvcon running and sends it commands; so does this (MakeMkvLink).
// Measured on three titles of LOONEY_TUNES_GOLDEN_DISC_2: 42.9 s against
// 115.7 s, the files the same size.
//
// One exchange: a call is sent; MakeMKV answers with any number of
// callbacks, each acknowledged with ClientDone, and then Return. Opening
// and saving are jobs, which carry on after their call returns, so OnIdle
// is called until the job is left.
//
// MakeMKV's messages go to the log as "MSG:<code> <text>", its steps as
// PRGT and PRGC lines, which RipLog keeps only with verbose logging, as it
// does the command line's. Its "saved" answer means nothing: it gives the
// same one for a save that was cancelled (measured 2026-12-15), so the
// messages decide.
//
// A DVD can also be opened in manual mode, for chapters MakeMKV leaves out
// of a title by itself (DvdParts): it then asks which titles to open and is
// given a "title selection string" (www.makemkv.com/manualdvd), a token for
// each: "3:2" is chapter 2 of title 3. It lists one title per token, in
// their order. The question and its answers are MakeMKV's own window's
// (mainwnd.cpp and apdefs.h in its open-source part).
//
// Everything here blocks its thread until MakeMKV is done, so it runs on
// a worker thread (RipView starts MakeMkvRip on one). Cancelling the token
// ends makemkvcon and throws OperationCanceledException.
// ============================================================

using System.IO;
using System.Text;

namespace TranscodeTools;

internal sealed class MakeMkvSession : IDisposable
{
    private const uint MinimumLengthSetting = 1;
    private const uint NoDriveScan          = 1;   // the command line's --noscan
    private const uint OpenNormally         = 0;
    private const uint OpenManually         = 1;   // asks for the titles to open
    private const uint WhichTitlesQuestion  = 6220;
    private const uint AnswerYes            = 0;   // with the text typed
    private const uint SelectedBit          = 1;
    private const uint NoAnswer             = 0xFFFFFFFF;
    private const double BarMaximum         = 65536;
    private const int  PollMs               = 25;

    // GetItemInfo's attribute for an item's type, and the type of cover art.
    private const uint TypeAttribute  = 1;
    private const uint AttachmentType = 6214;

    private const uint VersionString = 1;

    private const string NoMessage = "it gave no reason";

    // MakeMKV's message codes, the same numbers the command line prints.
    private const uint SaveFailed   = 5003;   // "Failed to save title 0 to file ..."
    private const uint TitlesSaved  = 5005;   // "1 titles saved"

    private readonly MakeMkvLink _link;
    private readonly TextWriter _log;
    private readonly string? _selection;
    private readonly Dictionary<uint, ulong> _titles = new();
    private readonly List<ulong> _tracks = new();

    private int    _jobsLeft;
    private bool   _inJob;
    private uint   _bar;
    private bool   _saved;
    private string _lastMessage = NoMessage;
    private string? _saveError;

    // Opens the backup: a DVD's image or a Blu-ray's folder. The title
    // numbers are the info run's, given the same minimum length. With a
    // `selection` (a DVD only) it is opened in manual mode, and the titles are
    // the selection's, from 0. Throws MakeMkvException when MakeMKV can't be
    // connected to or won't open it.
    public static MakeMkvSession Open(
        string makeMkvPath, string backupPath, int minimumLength, string? selection, TextWriter log, CancellationToken token)
    {
        var session = new MakeMkvSession(MakeMkvLink.Connect(makeMkvPath, log, token), selection, log);
        try
        {
            session.OpenBackup(backupPath, (uint)minimumLength);
            return session;
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    private MakeMkvSession(MakeMkvLink link, string? selection, TextWriter log)
    {
        _link      = link;
        _selection = selection;
        _log       = log;
    }

    public int TitleCount => _titles.Count;

    public string Version => Call(MakeMkvCommand.GetAppString, new[] { VersionString, 0u, 0u }).Text;

    // makemkvcon has gone, so nothing more can be saved.
    public bool HasEnded => _link.HasExited;

    // Saves one title into `folder` under MakeMKV's own name for it. Null
    // when it was saved; otherwise why not, in MakeMKV's words. `progress`
    // gets MakeMKV's bar for the save, 0..1.
    public string? SaveTitle(int number, string folder, IProgress<double> progress)
    {
        if (!_titles.ContainsKey((uint)number))
            return $"MakeMKV lists no title {number}";

        foreach (var (title, handle) in _titles)
            SetSelected(handle, title == number);
        Call(MakeMkvCommand.SetOutputFolder, Array.Empty<uint>(), folder);

        // Cleared so that nothing of the job before is read as this one's.
        _bar         = 0;
        _saved       = false;
        _saveError   = null;
        _lastMessage = NoMessage;

        RunJob(MakeMkvCommand.SaveAllSelectedTitles, Array.Empty<uint>(), null,
               () => progress.Report(Math.Clamp(_bar / BarMaximum, 0, 1)));
        return _saved && _saveError == null
            ? null
            : _saveError ?? $"MakeMKV did not save it: {_lastMessage}";
    }

    public void Dispose()
    {
        try
        {
            if (!HasEnded) Call(MakeMkvCommand.SignalExit, Array.Empty<uint>());
        }
        catch (Exception ex) when (ex is MakeMkvException or OperationCanceledException)
        {
            // It went before it could answer, which is all that was asked.
        }
        _link.Dispose();
    }

    // MakeMKV wants its drive list settled before anything is opened, as its
    // own window does at start-up; opened mid-scan it lists no titles.
    private void OpenBackup(string path, uint minimumLength)
    {
        Call(MakeMkvCommand.SetSettingInt, new[] { MinimumLengthSetting, minimumLength });
        Call(MakeMkvCommand.UpdateAvailableDrives, new[] { NoDriveScan });
        while (_inJob) Idle();

        var mode   = _selection == null ? OpenNormally : OpenManually;
        var opened = RunJob(MakeMkvCommand.OpenFile, new[] { mode }, path, () => { });
        if (opened.Args.FirstOrDefault() == 0 || _titles.Count == 0)
            throw new MakeMkvException($"MakeMKV did not open {path}: {_lastMessage}");

        // A disc's cover art is listed among its tracks and ticked. The
        // command line never saves it, so it is unticked.
        foreach (var track in _tracks)
            if (Call(MakeMkvCommand.GetItemInfo, Args(track, TypeAttribute)).Args.FirstOrDefault() == AttachmentType)
                SetSelected(track, false);
    }

    private void SetSelected(ulong item, bool selected)
    {
        var state  = Call(MakeMkvCommand.GetItemState, Args(item)).Args[0];
        var wanted = selected ? state | SelectedBit : state & ~SelectedBit;
        if (wanted != state) Call(MakeMkvCommand.SetItemState, Args(item, wanted));
    }

    private static uint[] Args(ulong handle, params uint[] more) =>
        new[] { (uint)handle, (uint)(handle >> 32) }.Concat(more).ToArray();

    // Waits for the count of jobs left to move on, which also covers a job
    // that starts a moment after its call has returned. `poll` runs between
    // polls.
    private MakeMkvFrame RunJob(MakeMkvCommand command, uint[] args, string? text, Action poll)
    {
        var before = _jobsLeft;
        var result = Call(command, args, text);
        while (_jobsLeft == before)
        {
            Idle();
            poll();
        }
        return result;
    }

    private void Idle()
    {
        Call(MakeMkvCommand.OnIdle, Array.Empty<uint>());
        Thread.Sleep(PollMs);
    }

    // One exchange. Once one has broken off, MakeMKV and this side no longer
    // agree on whose turn it is, so makemkvcon is ended, which also lets go
    // of the file it was writing.
    private MakeMkvFrame Call(MakeMkvCommand command, uint[] args, string? text = null)
    {
        try
        {
            return Exchange(command, args, text);
        }
        catch (MakeMkvException)
        {
            _link.Kill();
            throw;
        }
    }

    private MakeMkvFrame Exchange(MakeMkvCommand command, uint[] args, string? text)
    {
        _link.Send(command, args, text == null ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(text + '\0'));
        while (true)
        {
            var reply = _link.Receive();
            switch (reply.Command)
            {
                case MakeMkvCommand.Return:
                    return reply;
                case MakeMkvCommand.Exit or MakeMkvCommand.FatalError or MakeMkvCommand.OutOfMemory:
                    throw new MakeMkvException($"MakeMKV stopped ({reply.Command}): {_lastMessage}");
                default:
                    var (answer, data) = TakeIn(reply);
                    _link.Send(MakeMkvCommand.ClientDone, answer, data);
                    break;
            }
        }
    }

    // Takes in one callback and gives what to acknowledge it with. MakeMKV
    // is waiting for that, so nothing here may call it.
    private (uint[] Answer, byte[] Data) TakeIn(MakeMkvFrame callback)
    {
        var args = callback.Args;
        switch (callback.Command)
        {
            case MakeMkvCommand.EnterJob:
                _inJob = true;
                break;
            case MakeMkvCommand.LeaveJob:
                _inJob = false;
                _jobsLeft++;
                break;
            case MakeMkvCommand.TotalName:
                _log.WriteLine($"PRGT:{args[0]}");
                break;
            case MakeMkvCommand.CurrentName:
                _log.WriteLine($"PRGC:{args[0]}");
                break;
            case MakeMkvCommand.TotalBar:
                _bar = args[0];
                break;
            case MakeMkvCommand.DiscInfo:
                _titles.Clear();
                _tracks.Clear();
                break;
            case MakeMkvCommand.TitleInfo:
                _titles[args[0]] = callback.Handle(1);
                break;
            case MakeMkvCommand.TrackInfo:
                _tracks.Add(callback.Handle(2));
                break;
            case MakeMkvCommand.Message:
                TakeInMessage(args[0], callback.Text);
                return (new uint[] { 0 }, Array.Empty<byte>());
            case MakeMkvCommand.Question when args[0] == WhichTitlesQuestion && _selection != null:
                _log.WriteLine($"MakeMKV asked which titles to open: {_selection}");
                return (new[] { AnswerYes }, Encoding.UTF8.GetBytes(_selection + '\0'));
            // Any other question MakeMKV's window would put to the user. With
            // no answer it takes its own default.
            case MakeMkvCommand.Question:
                _log.WriteLine($"MakeMKV asked (code {args[0]}) and was left to its default");
                return (new[] { NoAnswer }, new byte[] { 0 });
            case MakeMkvCommand.None or MakeMkvCommand.UpdateDrive or MakeMkvCommand.CurrentBar
                or MakeMkvCommand.CurrentInfo or MakeMkvCommand.ChapterInfo:
                break;
            default:
                _log.WriteLine($"MakeMKV sent a callback not known here ({(byte)callback.Command})");
                return (new uint[] { 0 }, Array.Empty<byte>());
        }
        return (Array.Empty<uint>(), Array.Empty<byte>());
    }

    private void TakeInMessage(uint code, string text)
    {
        if (text.Length == 0) return;
        _log.WriteLine($"MSG:{code} {text}");
        _lastMessage = text;
        if (code == TitlesSaved) _saved = true;
        if (code == SaveFailed)  _saveError = text;
    }
}
