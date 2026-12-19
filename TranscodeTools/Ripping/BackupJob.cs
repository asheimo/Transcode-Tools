// ============================================================
// BackupJob.cs
// ------------------------------------------------------------
// The first pipeline stage: one decrypted backup of a disc, made
// by makemkvcon in robot mode (-r), written as
// <Backup>\ISO\<DISC>.iso, logged to the disc's backup.log through the
// caller's RipLog session (<Backup>\Logs\<DISC>\, group M).
//
// One makemkvcon run (through MakeMkv.RunAsync):
//   `-r --noscan backup --decrypt --progress=-same disc:N <path>`
//   makes the image. N is MakeMKV's index for the drive letter, from
//   the drive map MakeMkv reads in the background (MakeMkv.DriveIndexAsync).
//   --noscan is there to keep MakeMKV off every other drive: without
//   it each makemkvcon start reads the disc in every drive (measured,
//   MakeMKV 2.1.0). That is thought to be why E: sat seeking while D:
//   backed up (2026-12-17); AL-T3 tests it. Until 2026-12-18 each
//   backup first ran `info disc:9999` itself, scanning every drive.
//   MakeMKV's docs call <path> a destination folder. For a DVD, a
//   path without a trailing backslash becomes the image file itself
//   (measured with MakeMKV 1.18.3), so the path passed is the
//   finished ISO's own name.
//
// For a Blu-ray the same path becomes a BDMV folder (measured,
// MakeMKV 1.18.3), so the backup is checked, sized and deleted
// through DiscStore.Backup*, which take either.
//
// Success is makemkvcon exiting with 0 AND the backup existing. The
// docs do not say what a successful backup prints, so no message
// text is relied on. On failure or cancel the partial backup is
// deleted: left in ISO\ it would look like a finished backup.
//
// Runs off the UI thread. Progress is reported through
// IProgress<MakeMkvProgress>, created on the UI thread by the caller.
// ============================================================

using System.IO;

namespace TranscodeTools;

public static class BackupJob
{
    // Runs the whole backup for the disc in `driveLetter` ("D:").
    // Throws MakeMkvException on failure, OperationCanceledException on
    // cancel; in both cases the partial backup has been removed.
    public static async Task RunAsync(
        string makeMkvPath,
        string driveLetter,
        string discName,
        string isoPath,
        TextWriter log,
        IProgress<MakeMkvProgress> progress,
        CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(isoPath)!);

        log.WriteLine($"Disc:  {discName}");
        log.WriteLine($"Drive: {driveLetter}");
        log.WriteLine(new string('-', 60));
        log.WriteLine();

        bool succeeded = false;
        try
        {
            var index = await MakeMkv.DriveIndexAsync(makeMkvPath, driveLetter, token);
            log.WriteLine($"{driveLetter.TrimEnd('\\')} is MakeMKV disc:{index}");
            log.WriteLine();

            var args   = new[] { "-r", "--noscan", "backup", "--decrypt", "--progress=-same", $"disc:{index}", isoPath };
            var result = await MakeMkv.RunAsync(makeMkvPath, args, log, progress, token);

            if (result.ExitCode != 0)
                throw MakeMkv.ExitFailure(result);

            if (!DiscStore.BackupExists(isoPath))
                throw new MakeMkvException($"MakeMKV finished but {isoPath} was not created.");

            log.WriteLine();
            log.WriteLine($"Backup complete: {isoPath} ({DiscStore.BackupBytes(isoPath):N0} bytes)");
            succeeded = true;
        }
        catch (OperationCanceledException)
        {
            log.WriteLine();
            log.WriteLine("Cancelled.");
            throw;
        }
        catch (MakeMkvException ex)
        {
            log.WriteLine();
            log.WriteLine($"Failed: {ex.Message}");
            throw;
        }
        finally
        {
            if (!succeeded)
                DeletePartialBackup(isoPath, log);
        }
    }

    private static void DeletePartialBackup(string isoPath, TextWriter log)
    {
        if (!DiscStore.BackupExists(isoPath)) return;
        try
        {
            DiscStore.DeleteBackup(isoPath);
            log.WriteLine($"Partial backup deleted: {isoPath}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.WriteLine($"Partial backup could not be deleted: {isoPath}: {ex.Message}");
        }
    }
}
