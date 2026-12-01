// ============================================================
// RipQueue.cs
// ------------------------------------------------------------
// How many discs Rip Disc rips at once (Andy, 2026-12-01): Preferences ->
// Rip -> Discs ripped at once, default 1. A Rip Disc over the limit
// waits here, its row reading Queued, and starts by itself when a disc
// ahead of it finishes, in the order Rip Disc was clicked. Cancelling a
// queued disc takes it out of line; nothing of it has run.
//
// The limit is read each time a place is handed out, so a change in
// Preferences applies to discs not yet started, and a disc already
// ripping carries on. A raised limit starts queued discs straight away
// (Advance, called when Preferences closes).
//
// Used on the UI thread only (RipView), so it needs no locks.
// ============================================================

namespace TranscodeTools;

public sealed class RipQueue
{
    private readonly LinkedList<TaskCompletionSource> _waiting = new();
    private int _running;

    private static int Limit => Math.Max(1, AppSettings.Instance.RipDiscsAtOnce);

    // Returns once the disc may rip. Every return holds a place, given
    // back with Release. Throws OperationCanceledException when `token`
    // is cancelled while the disc is queued; no place is held then.
    public async Task EnterAsync(CancellationToken token)
    {
        if (_waiting.Count == 0 && _running < Limit)
        {
            _running++;
            return;
        }

        var turn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var node = _waiting.AddLast(turn);
        using (token.Register(() =>
        {
            if (node.List == null) return;   // already handed its place
            _waiting.Remove(node);
            turn.TrySetCanceled(token);
        }))
        {
            await turn.Task;
        }
    }

    public void Release()
    {
        _running--;
        Advance();
    }

    // Hands free places to the discs waiting longest.
    public void Advance()
    {
        while (_running < Limit && _waiting.First is { } next)
        {
            _waiting.RemoveFirst();
            _running++;
            next.Value.TrySetResult();
        }
    }
}
