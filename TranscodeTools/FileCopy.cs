// ============================================================
// FileCopy.cs
// ------------------------------------------------------------
// Copies one file with progress, and can be cancelled. The Run window
// uses it for a Remux file with no settings, in place of robocopy
// (Andy, 2026-12-30).
// ============================================================

using System.IO;
using System.Threading;

namespace TranscodeTools;

internal static class FileCopy
{
    private const int BufferSize = 4 * 1024 * 1024;

    // Copies source to a new file at destination, keeping its created and
    // modified dates, and checks the copy is the source's size. progress gets
    // each whole percent, on a worker thread. Returns the bytes copied, or
    // null when cancelled: an exception for that would stop the debugger at
    // every Cancel (Andy, 2026-12-30).
    //
    // Throws IOException (no room for the file, or a copy of the wrong size)
    // or UnauthorizedAccessException. What was written when it is cancelled
    // or fails is left for the caller to delete.
    public static Task<long?> CopyAsync(string source, string destination, Action<int> progress, CancellationToken cancel) =>
        Task.Run(() => Copy(source, destination, progress, cancel));

    private static long? Copy(string source, string destination, Action<int> progress, CancellationToken cancel)
    {
        long total;
        using (var from = new FileStream(source, new FileStreamOptions
               {
                   Mode       = FileMode.Open,
                   Access     = FileAccess.Read,
                   Share      = FileShare.Read,
                   Options    = FileOptions.SequentialScan,
                   BufferSize = 0,
               }))
        {
            total = from.Length;
            using var to = new FileStream(destination, new FileStreamOptions
            {
                Mode              = FileMode.CreateNew,
                Access            = FileAccess.Write,
                Share             = FileShare.None,
                BufferSize        = 0,
                PreallocationSize = total,   // too little room fails here, not at the end
            });

            var  buffer = new byte[BufferSize];
            long copied = 0;
            var  shown  = -1;
            int  read;
            while ((read = from.Read(buffer)) > 0)
            {
                if (cancel.IsCancellationRequested) return null;
                to.Write(buffer, 0, read);
                copied += read;

                var percent = (int)(copied * 100 / total);
                if (percent == shown) continue;
                shown = percent;
                progress(percent);
            }
        }

        var written = new FileInfo(destination).Length;
        if (written != total)
            throw new IOException($"The copy is {written:N0} bytes, but the source is {total:N0}.");

        File.SetCreationTimeUtc(destination, File.GetCreationTimeUtc(source));
        File.SetLastWriteTimeUtc(destination, File.GetLastWriteTimeUtc(source));
        return total;
    }
}
