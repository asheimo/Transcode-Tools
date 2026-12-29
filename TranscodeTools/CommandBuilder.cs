// ============================================================
// CommandBuilder.cs
// ------------------------------------------------------------
// Builds the mkvmerge command (Remux) or ffmpeg command (Transcode)
// from the current track table state.
//
// In the original VB.NET app this logic lived inside the large
// CreateCommandSettingsString() function in Form1.vb alongside
// the save/load file logic. Here we separate concerns:
//   - CommandBuilder  → builds the command string
//   - MainWindow      → handles save/load, UI feedback
//
// Both methods return the complete command for one file. Nothing
// saves it: a file's settings are a JSON record of its choices
// (FileSettings), and the command is built from them each time —
// by RunRemux when the file runs, by MainWindow for View Command.
// ============================================================

using System.Collections.ObjectModel;
using System.Text;
using System.IO;

namespace TranscodeTools;

public static class CommandBuilder
{
    // ── Remux command ─────────────────────────────────────────────────
    // Builds a mkvmerge command from the Remux track tables.
    //
    // Parameters:
    //   outputFile       — the full path mkvmerge writes
    //   inputFiles       — the full path of the source .mkv, or of each part
    //                      of a joined title in order (JoinedTitles)
    //   audioTracks      — current state of the audio ListView (may be reordered)
    //   subtitleTracks   — current state of the subtitle ListView
    //   extraOptions     — a joined title's frame rate tag (JoinCheck.RatesTag)
    //                      and cuts (JoinCuts.SplitOptionAsync), or a split
    //                      title's new files (SplitTitles.SplitOptionAsync)
    //
    // Returns the complete mkvmerge command string, or throws an
    // InvalidOperationException if no audio tracks are selected.
    public static string BuildRemuxCommand(
        string outputFile,
        IReadOnlyList<string> inputFiles,
        ObservableCollection<RemuxAudioTrack> audioTracks,
        ObservableCollection<RemuxSubtitleTrack> subtitleTracks,
        string extraOptions = "")
    {
        // ── Validate audio selection ──────────────────────────────────
        // mkvmerge requires at least one audio track. Match the original
        // app's behaviour of aborting if none are selected.
        var selectedAudio = audioTracks.Where(t => t.IsSelected).ToList();
        if (selectedAudio.Count == 0)
            throw new InvalidOperationException(
                "No audio tracks selected. Please select at least one audio track.");

        var selectedSubtitles = subtitleTracks.Where(t => t.IsSelected).ToList();

        // The output has the title's own name, which a joined title's parts don't.
        var nameNoExt    = Path.GetFileNameWithoutExtension(outputFile);
        var mkvMergePath = AppSettings.Instance.MKVMerge_Path;
        var options      = AppSettings.Instance.MKVMerge_Options;

        // Which tracks to take from a file. mkvmerge applies these to the next
        // file only, so a joined title repeats them for each part.
        var tracksToKeep = $" --video-tracks 0 --audio-tracks {string.Join(",", selectedAudio.Select(t => t.OriginalTrackIndex))}" +
            (selectedSubtitles.Count > 0
                ? $" --subtitle-tracks {string.Join(",", selectedSubtitles.Select(t => t.OriginalTrackIndex))}"
                // Without this flag, mkvmerge includes all subtitle tracks by default.
                : " --no-subtitles");

        // StringBuilder is more efficient than string concatenation in a loop.
        // In VB.NET you would use String.Concat or &= — same idea, but
        // StringBuilder avoids creating a new string object on every append.
        var sb = new StringBuilder();

        // ── Base: mkvmerge --output "outputFile" ─────────────────────
        sb.Append($"\"{mkvMergePath}\" --output \"{outputFile}\"");

        // ── Title ─────────────────────────────────────────────────────
        sb.Append($" --title \"{MetadataTitle(nameNoExt)}\"");

        // ── Default video track ───────────────────────────────────────
        // Video is always track 0 and always included. The original always
        // hardcoded this, and we do the same.
        sb.Append(" --default-track 0");

        // ── Default audio track ───────────────────────────────────────
        // The track marked IsDefault gets --default-track <index>.
        // Any track explicitly NOT default gets --default-track <index>:0
        // (the ":0" tells mkvmerge to clear the default flag).
        var defaultAudio = selectedAudio.FirstOrDefault(t => t.IsDefault);
        if (defaultAudio != null)
            sb.Append($" --default-track {defaultAudio.OriginalTrackIndex}");

        foreach (var t in selectedAudio.Where(t => !t.IsDefault))
            sb.Append($" --default-track {t.OriginalTrackIndex}:0");

        // ── Default subtitle track ────────────────────────────────────
        var defaultSubtitle = selectedSubtitles.FirstOrDefault(t => t.IsDefault);
        if (defaultSubtitle != null)
            sb.Append($" --default-track {defaultSubtitle.OriginalTrackIndex}");

        // ── Forced subtitle tracks ────────────────────────────────────
        foreach (var t in selectedSubtitles.Where(t => t.IsForced))
            sb.Append($" --forced-track {t.OriginalTrackIndex}");

        // ── Tracks to keep ────────────────────────────────────────────
        sb.Append(tracksToKeep);

        // ── Subtitle track names ──────────────────────────────────────
        // Per-track names: mkvmerge --track-name <TID>:"name" writes
        // the Matroska "Name" header element. Only emit when the user
        // actually has a title set — empty string means "use source
        // value" (or, for untitled source tracks, leave it blank).
        // Any double-quote in the title is stripped defensively since
        // it would break argument quoting; backslash is left alone
        // (mkvmerge treats it literally, not as an escape).
        foreach (var t in selectedSubtitles.Where(t => !string.IsNullOrWhiteSpace(t.Title)))
        {
            var safeTitle = t.Title.Replace("\"", "");
            sb.Append($" --track-name {t.OriginalTrackIndex}:\"{safeTitle}\"");
        }

        // ── Track order ───────────────────────────────────────────────
        // If the user has reordered audio or subtitle tracks via drag and
        // drop, we need to tell mkvmerge the physical output order using
        // --track-order; it ignores the order of the lists above.
        // Format: --track-order 0:0,0:2,0:1,0:3,...
        // (all from file 0, in the order the user arranged them)
        //
        // We only add this if either is NOT in ascending index order, to
        // avoid cluttering the command for the common case where the user
        // hasn't reordered anything.
        if (!IsAscendingOrder(selectedAudio.Select(t => t.OriginalTrackIndex)) ||
            !IsAscendingOrder(selectedSubtitles.Select(t => t.OriginalTrackIndex)))
        {
            // Video is always first (0:0), then audio in user order, then subtitles
            var trackOrderParts = new List<string> { "0:0" };
            trackOrderParts.AddRange(selectedAudio.Select(t => $"0:{t.OriginalTrackIndex}"));
            trackOrderParts.AddRange(selectedSubtitles.Select(t => $"0:{t.OriginalTrackIndex}"));
            sb.Append($" --track-order {string.Join(",", trackOrderParts)}");
        }

        // ── MKVMerge options from preferences ────────────────────────
        if (!string.IsNullOrWhiteSpace(options))
            sb.Append($" {options.Trim()}");

        // ── Frame rate tag, cuts and splits ───────────────────────────
        sb.Append(extraOptions);

        // ── Input files ───────────────────────────────────────────────
        sb.Append($" \"{inputFiles[0]}\"");
        foreach (var part in inputFiles.Skip(1))
            sb.Append($"{tracksToKeep} + \"{part}\"");

        return sb.ToString();
    }

    // Keeps every track, for a joined or split title with no saved settings: as
    // a file with none is copied as it is.
    public static string BuildKeepAllCommand(string outputFile, IReadOnlyList<string> inputFiles, string extraOptions = "") =>
        $"\"{AppSettings.Instance.MKVMerge_Path}\" --output \"{outputFile}\"" +
        $" --title \"{MetadataTitle(Path.GetFileNameWithoutExtension(outputFile))}\"" +
        extraOptions +
        $" {string.Join(" + ", inputFiles.Select(file => $"\"{file}\""))}";

    // Gives a finished file the title from its own name, which mkvmerge can't do
    // for each file of a split. mkvpropedit comes with mkvmerge.
    public static string BuildTitleCommand(string file, string finalName) =>
        $"\"{MkvPropEditPath}\" --quiet \"{file}\" --edit info --set \"title={MetadataTitle(Path.GetFileNameWithoutExtension(finalName))}\"";

    public static string MkvPropEditPath =>
        Path.Combine(Path.GetDirectoryName(AppSettings.Instance.MKVMerge_Path) ?? "", "mkvpropedit.exe");

    // Splits a command into the program and its arguments. The program
    // is quoted in every command CommandBuilder writes.
    internal static (string Exe, string Args) SplitCommand(string command)
    {
        if (command.StartsWith('"'))
        {
            var endQuote = command.IndexOf('"', 1);
            return (command[1..endQuote], command[(endQuote + 1)..].Trim());
        }

        var firstSpace = command.IndexOf(' ');
        return firstSpace > 0
            ? (command[..firstSpace], command[(firstSpace + 1)..].Trim())
            : (command, "");
    }

    // ── Title metadata ────────────────────────────────────────────────
    // The title written inside the .mkv, from the file's name: without its
    // Plex tags ({tmdb-N}, {edition-X}), then without the ending after the
    // last dash when that is a resolution or an extras type. Any other dash
    // is part of the title (Andy, 2026-12-15).
    //   Sergeant York (1941) {tmdb-16442}-1080p       → Sergeant York (1941)
    //   Sergeant York - Of God And Country-featurette → Sergeant York - Of God And Country
    private static string MetadataTitle(string nameNoExt)
    {
        var name = FileListing.PlexTags.Replace(nameNoExt, "");
        name = MainWindow.ResolutionSuffix.Replace(name, "");
        if (TitleType.SuffixOf(name) is { } extra)
            name = name[..^(extra.Suffix.Length + 1)];
        return name.Trim();
    }

    // ── Transcode command ─────────────────────────────────────────────
    // Builds a direct ffmpeg command using hardware acceleration.
    // The vendor is determined by AppSettings.Instance.GpuVendor:
    //   "NVIDIA" (default) → CUDA/NVENC pipeline
    //   "Intel"            → QSV pipeline
    //
    // NVIDIA CUDA pipeline:
    //   -hwaccel cuda -hwaccel_output_format cuda   keep pipeline on GPU
    //   -c:v <codec>                                 ffmpeg's own decoder, on the card
    //   -map 0:v:0 -c:v hevc_nvenc / h264_nvenc     hardware encode
    //   -preset p1–p7                                quality/speed
    //   -profile main10                              always: hevc output (faster than -highbitdepth)
    //   -filter:v scale_cuda=format=yuv420p          always: NVENC (overlay_cuda requires yuv420p)
    //   -filter:v yadif_cuda=mode=1                  only: interlaced source (before scale_cuda)
    //
    // Intel QSV pipeline:
    //   -hwaccel qsv -hwaccel_output_format qsv      keep pipeline on QSV surfaces
    //   -c:v <codec>_qsv                             hardware decode
    //   -map 0:v:0 -c:v hevc_qsv / h264_qsv         hardware encode
    //   -preset veryfast/fast/medium/slow/veryslow   quality/speed
    //   -filter:v scale_qsv=format=p010le            only: hevc, 8-bit source
    //   -filter:v deinterlace_qsv                    only: interlaced source
    //
    // Shared (both vendors):
    //   -map 0:a:N -c:a copy / eac3 / ac3           per audio track
    //   -b:a:N <bitrate>k                            when encoding audio
    //   -map 0:s:N -c:s copy                         per subtitle track (non-burned)
    //   -filter_complex + scale_npp/scale2ref_npp     subtitle burn (NVENC + NPP only)
    //   HDR10 color metadata flags                   bt2020 sources only
    //   DoVi copy path                               bypasses all hwaccel
    //
    // Note: -colorspace:v bt709 is intentionally omitted — breaks the CUDA pipeline.
    //
    // outputFile / inputFile are full paths. qualityFlags: the file's own
    // saved flags; null uses the active vendor's flags from Preferences.
    //
    // Throws InvalidOperationException if no audio tracks exist.
    public static string BuildTranscodeCommand(
        string outputFile,
        string inputFile,
        ObservableCollection<TranscodeVideoTrack> videoTracks,
        ObservableCollection<TranscodeAudioTrack> audioTracks,
        ObservableCollection<TranscodeSubtitleTrack> subtitleTracks,
        bool verboseLogging = false,
        string? qualityFlags = null)
    {
        // ── Validate audio selection ──────────────────────────────────
        // Block if no audio tracks exist at all (invalid source file)
        // or if the user has deselected every track.
        if (audioTracks.Count == 0)
            throw new InvalidOperationException(
                "No audio tracks found. The source file may be invalid.");

        if (!audioTracks.Any(t => t.IsSelected))
            throw new InvalidOperationException(
                "No audio tracks are selected. Please select at least one audio track.");

        var ffmpegPath = AppSettings.Instance.FFmpeg_Path;
        var video      = videoTracks.FirstOrDefault();
        var sb         = new StringBuilder();

        // ── Dolby Vision: copy-only path ──────────────────────────────
        // DoVi RPU data cannot survive NVENC re-encoding — the encoder
        // discards it entirely. The only way to preserve Dolby Vision is
        // to stream-copy the video track. We detect this via the
        // OutputFormat value set by FfprobeService when DoVi is found.
        //
        // The copy path skips hwaccel/nvenc entirely and emits
        // a much simpler command: ffmpeg -i input -c:v copy + audio/subs.
        var isDoVi = video != null &&
            video.OutputFormat.Equals("copy (DoVi)", StringComparison.OrdinalIgnoreCase);

        // Build the loglevel/stats flags once — used in both paths below.
        // Verbose mode: the user-selected log level (output goes to the log
        // file; the Run window shows a ticker instead). Normal mode: errors only.
        // -stats in both: its last line has the frames written, which the Run
        // window checks.
        var logLevel = verboseLogging ? AppSettings.Instance.FfmpegLogLevel : "error";
        var logFlags = $"-loglevel {logLevel} -stats";

        if (isDoVi)
        {
            sb.Append($"\"{ffmpegPath}\"");
            sb.Append($" -y {logFlags}");
            sb.Append(" -analyzeduration 100M -probesize 100M");
            sb.Append($" -i \"{inputFile}\"");
            sb.Append(" -map 0:v:0 -c:v copy");

            // Audio — selection-aware, sub-row-aware loop (same logic as NVENC path).
            // outIdx tracks the 0-based output audio index for -c:a:N / -b:a:N flags.
            // Sub-rows map the parent's source stream index but encode independently.
            AppendAudioArgs(sb, audioTracks);

            // Subtitles — copy all tracks
            for (int i = 0; i < subtitleTracks.Count; i++)
                sb.Append($" -map 0:s:{i} -c:s:{i} copy");

            sb.Append($" \"{outputFile}\"");
            return sb.ToString();
        }

        // ── Normal hardware encode path (SDR and HDR10/HLG) ──────────
        // Branches on GpuVendor: "Intel" → QSV pipeline; anything else → NVENC.
        // The two paths differ only in hwaccel flags, decoder names, encoder
        // names, quality flags, and filter names. Audio, subtitles, HDR
        // metadata, logging, and the DoVi copy path above are shared.

        var useIntel = AppSettings.Instance.GpuVendor
            .Equals("Intel", StringComparison.OrdinalIgnoreCase);

        // ── Determine encode codec ────────────────────────────────────
        // User's OutputFormat choice drives this — same logic for both vendors.
        var useHevc     = video == null ||
            !video.OutputFormat.Equals("h.264", StringComparison.OrdinalIgnoreCase);

        var encodeCodec = useIntel
            ? (useHevc ? "hevc_qsv" : "h264_qsv")
            : (useHevc ? "hevc_nvenc" : "h264_nvenc");

        var preset = video?.Preset ?? AppSettings.Instance.DefaultPreset;

        // ── Determine hardware decoder ────────────────────────────────
        // Intel: QSV decoders, named <codec>_qsv.
        // NVIDIA: ffmpeg's own decoder for the format, which -hwaccel cuda
        // runs on the card; ffprobe's codec name is its name.
        var sourceCodec = video?.CodecName?.ToLowerInvariant() ?? "";

        string hwDecoder;
        if (useIntel)
        {
            // Intel QSV hardware decoders.
            // av1_qsv requires a 12th-gen (Alder Lake) or newer GPU; on older
            // hardware ffmpeg will fall back to software decode automatically
            // when the QSV session cannot be initialised for that codec.
            hwDecoder = sourceCodec switch
            {
                "h264"       => "h264_qsv",
                "hevc"       => "hevc_qsv",
                "mpeg2video" => "mpeg2_qsv",
                "vc1"        => "vc1_qsv",
                "vp8"        => "vp8_qsv",
                "vp9"        => "vp9_qsv",
                "av1"        => "av1_qsv",
                _            => "h264_qsv"   // fallback — flagged for future revisit
            };
        }
        else
        {
            // Not the older <codec>_cuvid decoders: they drop HDR10's
            // mastering display and light level, and label a DVD that names
            // no color format "gbr", which stops the transcode if the disc
            // names one later (measured 2026-12-16).
            hwDecoder = sourceCodec;
        }

        // ── Determine whether 10-bit promotion is needed ──────────────
        // Only relevant when output is HEVC. If the source pixel format already
        // contains "10" (e.g. yuv420p10le) it is already 10-bit and no
        // promotion is needed. 8-bit sources (e.g. yuv420p) need promotion.
        //
        // NVENC path: -highbitdepth true + scale_cuda=format=p010le filter
        // QSV path:   vpp_qsv=format=p010le:out_range=tv
        //             vpp_qsv is the proper oneVPL VPP filter with documented
        //             out_range support — unlike scale_qsv which has no range
        //             control and expands limited-range input to full-range.
        var sourcePixFmt  = video?.PixelFormat?.ToLowerInvariant() ?? "";
        var sourceIs10bit = sourcePixFmt.Contains("10");
        var needs10bit    = useHevc && !sourceIs10bit;

        // ── Detect subtitle burn ──────────────────────────────────────
        // Only one track can be burned at a time (enforced by the UI).
        // Burn is NVENC-only — QSV does not support this path.
        // burnTrackIndex is the 0-based subtitle-relative index of the burned
        // track (its position in subtitleTracks), or -1 if no burn is active.
        var burnTrack = !useIntel
            ? subtitleTracks.Select((t, i) => (track: t, idx: i))
                            .FirstOrDefault(x => x.track.Burn)
            : default;
        var burnTrackIndex = burnTrack.track != null ? burnTrack.idx : -1;
        var hasBurn = burnTrackIndex >= 0;

        // ── Assemble command ──────────────────────────────────────────
        sb.Append($"\"{ffmpegPath}\"");

        // -y: overwrite output without prompting — required for unattended batch runs
        sb.Append($" -y {logFlags}");

        // -analyzeduration / -probesize: increases the amount of data ffmpeg reads
        // before starting. Required for PGS subtitle streams in MKV where the
        // dimensions are not declared in the container header.
        // Only affects startup analysis time, not encode speed.
        sb.Append(" -analyzeduration 100M -probesize 100M");

        // ── Hardware acceleration and decoder flags (before -i) ───────
        if (useIntel)
        {
            // QSV pipeline: -hwaccel qsv keeps frames in QSV memory surfaces
            // through decode → filter → encode without a GPU↔CPU round trip.
            // -hwaccel_output_format qsv tells the decoder to leave decoded
            // frames in QSV surface format rather than copying to system RAM.
            sb.Append(" -hwaccel qsv -hwaccel_output_format qsv");
            sb.Append($" -c:v {hwDecoder}");
        }
        else
        {
            // A burn puts the film and the subtitle on one named connection to
            // the card. With one each, nothing keeps them in order: the next
            // subtitle can overwrite the current one before it is drawn, and
            // the two flicker back and forth (measured 2026-12-16).
            if (hasBurn)
                sb.Append(" -init_hw_device cuda=card -filter_hw_device card -hwaccel_device card");

            sb.Append(" -hwaccel cuda -hwaccel_output_format cuda");
            sb.Append($" -c:v {hwDecoder}");
        }

        sb.Append($" -i \"{inputFile}\"");

        // ── Video filter chain ────────────────────────────────────────
        // Must come before -map and encoder flags so ffmpeg can resolve
        // the [vout] label reference in -map [vout] on the burn path.
        //
        // NVENC filters:
        //   yadif_cuda=mode=1           — GPU deinterlace (interlaced sources only)
        //   scale_cuda=format=p010le    — 8-bit→10-bit on GPU (non-burn path)
        //   scale_cuda=format=yuv420p   — overlay_cuda requires yuv420p (burn path)
        //   -profile main10             — encoder handles 10-bit output
        //
        // QSV filters:
        //   vpp_qsv                     — oneVPL Video Processing Pipeline
        //   This single filter handles both deinterlace and format conversion
        //   with proper range control via out_range=tv. scale_qsv is NOT used
        //   as it has no range parameter and expands limited-range input to
        //   full-range during pixel format conversion.
        //
        //   format=p010le               — 8-bit→10-bit promotion (needs10bit only)
        //   out_range=tv                — preserve limited range (16-235/64-940)
        //                                 through the format conversion
        //   deinterlace=2               — advanced deinterlace (isInterlaced only)
        //
        // Order matters for NVENC: deinterlace must come before format conversion.
        // vpp_qsv handles both in a single filter pass so ordering is not an issue.
        var isInterlaced = video?.IsInterlaced ?? false;

        if (useIntel && (isInterlaced || needs10bit))
        {
            // Build vpp_qsv filter — combine deinterlace and/or format conversion
            // into a single filter pass with explicit limited-range output.
            var vppParts = new List<string>();

            if (needs10bit)
                vppParts.Add("format=p010le");

            // out_range=tv ensures limited-range pixel values are preserved
            // through the VPP conversion. Always emit for QSV to be safe.
            vppParts.Add("out_range=tv");

            // scale_mode=hq: use the high quality VPP processing path.
            // Default is auto which resolves to low_power, producing visibly
            // softer output during format conversion.
            vppParts.Add("scale_mode=hq");

            if (isInterlaced)
                vppParts.Add("deinterlace=2");

            sb.Append($" -filter:v vpp_qsv={string.Join(":", vppParts)}");
        }
        else if (!useIntel && hasBurn)
        {
            // ── NVENC burn path — scale_cuda + overlay_cuda ───────────
            // Confirmed working pipeline from testing:
            //   scale_cuda=format=yuv420p  overlay_cuda accepts yuv420p on
            //                              the base layer (not nv12, not p010le)
            //   fps=24000/1001             matches source frame rate for PGS sync
            //   format=yuva420p            CPU converts PGS bgra → yuva420p
            //   tpad                       holds the last subtitle frame, so the
            //                              subtitle side never ends first
            //   hwupload                   uploads subtitle frames to GPU, through
            //                              the film's connection (hwupload_cuda
            //                              opens its own)
            //   overlay_cuda               composites on GPU; shortest=1 ends it
            //                              with the film
            //
            // Without tpad and shortest=1 the output runs past the film: a
            // PGS subtitle names no end, ffmpeg gives the last one an end
            // about 50 days on, and fps fills the time with frames. shortest=1
            // alone can drop the film's last frames when the subtitles end
            // early.
            //
            // overlay_cuda does not support p010le input, so the picture is
            // 8-bit here; -highbitdepth has the encoder write 10-bit.
            //
            // Filter chain stages:
            //   1. [0:v] → yadif_cuda (interlaced only), scale_cuda=format=yuv420p → [main]
            //   2. [0:s:N] → fps,format=yuva420p,tpad,hwupload → [sub]
            //   3. [main][sub] → overlay_cuda → [vout]
            var filterParts = new List<string>();

            // Stage 1: deinterlace when needed, as on the non-burn path, then
            // scale_cuda — convert to yuv420p for overlay_cuda compatibility
            var deinterlace = isInterlaced ? "yadif_cuda=mode=1," : "";
            filterParts.Add($"[0:v]{deinterlace}scale_cuda=format=yuv420p[main]");

            // Stage 2: PGS subtitle — CPU decode, format convert, upload to GPU
            var fps = video?.FrameRate ?? "24000/1001";
            filterParts.Add($"[0:s:{burnTrackIndex}]fps={fps},format=yuva420p,tpad=stop=-1:stop_mode=clone,hwupload[sub]");

            // Stage 3: composite on GPU
            filterParts.Add("[main][sub]overlay_cuda=ts_sync_mode=nearest:shortest=1[vout]");

            sb.Append($" -filter_complex \"{string.Join(";", filterParts)}\"");
        }
        else if (!useIntel && (isInterlaced || needs10bit))
        {
            // NVENC path without burn: deinterlace and/or 8-bit→10-bit conversion.
            // -profile main10 on the encoder handles 10-bit output.
            // scale_cuda=format=p010le promotes the pixel format in the filter
            // graph before the encoder receives it.
            var filterParts = new List<string>();

            if (isInterlaced)
                filterParts.Add("yadif_cuda=mode=1");

            if (needs10bit)
                filterParts.Add("scale_cuda=format=p010le");

            sb.Append($" -filter:v {string.Join(",", filterParts)}");
        }

        // ── Video encode ──────────────────────────────────────────────
        // Burn path: -map [vout] references the filter_complex output label
        // defined above. Normal path: -map 0:v:0 maps the first video stream.
        sb.Append(hasBurn ? " -map [vout]" : " -map 0:v:0");
        sb.Append($" -c:v {encodeCodec}");

        // A joined file with more than one frame rate: ffmpeg times pictures
        // by the first rate, and drops those of a faster part. This clock has
        // a place for every usual rate, so each picture keeps its own time.
        if (video?.HasMixedRates == true)
            sb.Append(" -enc_time_base:v 1/120000");

        // NVENC HEVC: always use -profile main10.
        // Testing confirmed -profile main10 is faster than -highbitdepth +
        // scale_cuda=format=p010le (286 fps vs 278 fps on h264 1080p source),
        // and produces correct Main 10 output from the non-burn path.
        if (!useIntel && useHevc)
            sb.Append(" -profile main10");

        // Leaves out the source's timecodes. Works around an ffmpeg fault:
        // hevc_nvenc writes them in a form ffmpeg's own hevc_metadata (the
        // crop fix below) can't read, so every frame of a film that has them
        // fails there (measured 2026-12-16).
        if (!useIntel && useHevc)
            sb.Append(" -s12m_tc 0");

        // The burn path hands the encoder an 8-bit picture, and -profile main10
        // alone leaves the output 8-bit (measured 2026-12-16).
        if (!useIntel && useHevc && hasBurn)
            sb.Append(" -highbitdepth 1");

        // ── Subtitle-burn crop fix ────────────────────────────────────
        // scale_cuda keeps its frames in buffers rounded up to 32 both ways.
        // When overlay_cuda has to copy a frame before drawing on it, the copy
        // takes the buffer's size, and the added lines and columns come out
        // green: 8 lines under 1080, 16 columns beside a DVD's 720. Whether it
        // copies depends on timing, so the bar can't be foreseen.
        //
        // The fix sets the stream's own crop after the encode (metadata only,
        // no re-encode). It replaces the crop the encoder wrote rather than
        // adding to it, so it is right with or without the bar; see BurnCrop.
        if (!useIntel && hasBurn)
        {
            var crop   = new List<string>();
            var right  = BurnCrop(video?.SourceWidth  ?? 0, useHevc);
            var bottom = BurnCrop(video?.SourceHeight ?? 0, useHevc);
            if (right  > 0) crop.Add($"crop_right={right}");
            if (bottom > 0) crop.Add($"crop_bottom={bottom}");
            if (crop.Count > 0)
                sb.Append($" -bsf:v {(useHevc ? "hevc" : "h264")}_metadata={string.Join(":", crop)}");
        }

        // Preset: "None" omits the flag (NVENC auto-selects; QSV defaults to
        // "medium"). For QSV, omitting -preset disables -global_quality ICQ
        // mode, so "None" effectively falls back to QSV CBR — only do this
        // intentionally. Preset values p1–p7 are NVENC-only; QSV uses named
        // presets (veryfast/fast/medium/slow/veryslow). The UI exposes both
        // sets in VideoPresetOptions — the user is responsible for choosing
        // a value appropriate for the active vendor.
        if (!preset.Equals("None", StringComparison.OrdinalIgnoreCase))
            sb.Append($" -preset {preset}");

        // Quality flags — vendor-specific.
        // NVENC: -cq 19 -spatial-aq 1 -aq-strength 10  (constant quality + AQ)
        // QSV:   -global_quality 23 -look_ahead 1       (ICQ mode + look-ahead)
        qualityFlags ??= useIntel
            ? AppSettings.Instance.QsvQualityFlags
            : AppSettings.Instance.NvencQualityFlags;
        if (!string.IsNullOrWhiteSpace(qualityFlags))
            sb.Append($" {qualityFlags.Trim()}");

        // ── HDR10 / HLG color metadata passthrough ────────────────────
        // Identical for both vendors — ffmpeg color flags are encoder-agnostic.
        // When the source has bt2020 primaries (HDR10 or HLG), we must
        // explicitly tag the output stream with the same color metadata.
        // Without these flags, ffmpeg leaves the output untagged and
        // players fall back to SDR tone-mapping on HDR displays.
        //
        // The mastering display and light level have no flags: the decoder
        // reads them and the encoder writes them (on NVIDIA, HEVC output
        // with ffmpeg 8.0 or newer).
        //
        // DoVi is handled above via the copy path — this block is only
        // reached for SDR and HDR10/HLG sources.
        if (!string.IsNullOrWhiteSpace(video?.ColorPrimaries) &&
            video.ColorPrimaries.Equals("bt2020", StringComparison.OrdinalIgnoreCase))
        {
            sb.Append($" -color_primaries {video.ColorPrimaries}");

            if (!string.IsNullOrWhiteSpace(video.ColorTransfer))
                sb.Append($" -color_trc {video.ColorTransfer}");

            if (!string.IsNullOrWhiteSpace(video.ColorSpace))
                sb.Append($" -colorspace {video.ColorSpace}");
        }

        // ── Audio — per track ─────────────────────────────────────────
        // Selection-aware and sub-row-aware. See AppendAudioArgs below.
        AppendAudioArgs(sb, audioTracks);

        // ── Subtitles — per track ─────────────────────────────────────
        // Burned track is baked into the video stream — exclude it from
        // the output subtitle streams. All other tracks are copied.
        //
        // -map 0:s:i uses the SOURCE index (position in the input file).
        // -c:s:N uses the OUTPUT index (0-based position in the output).
        // These diverge when the burned track is skipped — e.g. if track 0
        // is burned and track 1 is copied, the output index is 0 not 1.
        int subOutIdx = 0;
        for (int i = 0; i < subtitleTracks.Count; i++)
        {
            if (i == burnTrackIndex) continue;
            sb.Append($" -map 0:s:{i} -c:s:{subOutIdx} copy");
            subOutIdx++;
        }

        sb.Append($" \"{outputFile}\"");

        return sb.ToString();
    }

    // ── ExpectedFrames ────────────────────────────────────────────────
    // The frames a whole transcode of this track writes, or null when the
    // source names no count. NVIDIA's deinterlacing makes one picture of each
    // half (yadif_cuda=mode=1), so it writes two for every interlaced picture.
    public static long? ExpectedFrames(TranscodeVideoTrack video)
    {
        if (video.SourceFrames <= 0)  return null;
        if (video.HasDoVi)            return video.SourceFrames;   // copied as it is

        var pictures = video.StoredAsFields ? video.SourceFrames / 2 : video.SourceFrames;
        var useIntel = AppSettings.Instance.GpuVendor.Equals("Intel", StringComparison.OrdinalIgnoreCase);
        return video.IsInterlaced && !useIntel ? pictures * 2 : pictures;
    }

    // ── BurnCrop ──────────────────────────────────────────────────────
    // How much of one side (width or height) of a burned picture to hide.
    // NVENC stores HEVC in multiples of 32, so what is over is hidden whether
    // or not the burn added it. H.264 is stored in multiples of 16: where that
    // isn't the multiple of 32 too (720, 2160), a crop would cut into a picture
    // that has no bar, so there is none.
    private static int BurnCrop(int size, bool hevc)
    {
        int over32 = (32 - size % 32) % 32;
        int over16 = (16 - size % 16) % 16;
        return hevc || over16 == over32 ? over32 : 0;
    }

    // ── AppendAudioArgs ───────────────────────────────────────────────
    // Builds the -map / -c:a / -b:a arguments for all audio tracks,
    // respecting IsSelected and sub-row parent mapping.
    //
    // Key rules:
    //   - Tracks with IsSelected = false are skipped entirely (not mapped).
    //   - Normal parent rows map their own OriginalTrackIndex as the source.
    //   - Sub-rows (IsSubRow = true) map their ParentTrackIndex as the source
    //     (same lossless stream) but encode with their own Format/BitRate.
    //   - outIdx is the 0-based OUTPUT index used for -c:a:N and -b:a:N.
    //     It only increments for tracks that are actually included.
    //   - ffmpeg -map 0:a:N uses the 0-based index WITHIN all audio streams
    //     in the file. We convert OriginalTrackIndex (which is the overall
    //     stream index including video) to the audio-relative index by
    //     tracking the position of each audio stream in the collection.
    //
    // Example with 3 source audio streams (stream indexes 1, 2, 3):
    //   Track 0 (stream 1, DTS-HD MA, selected, lossless) → -map 0:a:0 copy
    //   SubRow  (stream 1, eac3 derived, selected)        → -map 0:a:0 eac3
    //   Track 1 (stream 2, DTS, NOT selected)             → skipped
    //   Track 2 (stream 3, AC3, selected)                 → -map 0:a:2 copy
    //                                                        (source index 2, outIdx 2)
    private static void AppendAudioArgs(
        StringBuilder sb,
        ObservableCollection<TranscodeAudioTrack> audioTracks)
    {
        // Build a lookup: OriginalTrackIndex → audio-relative source index.
        // We need this because ffmpeg -map 0:a:N counts only audio streams,
        // but OriginalTrackIndex is the overall ffprobe stream index which
        // includes video (stream 0 is usually video, stream 1 is first audio).
        // We derive the audio-relative index by collecting all unique parent
        // OriginalTrackIndexes in collection order (sub-rows share their parent's).
        var sourceIndexMap = new Dictionary<int, int>();
        int audioRelIdx = 0;
        foreach (var t in audioTracks.Where(t => !t.IsSubRow))
        {
            sourceIndexMap[t.OriginalTrackIndex] = audioRelIdx++;
        }

        int outIdx = 0;
        foreach (var t in audioTracks)
        {
            if (!t.IsSelected) continue;

            // Determine which source audio stream to map.
            // Sub-rows use their parent's stream; parent rows use their own.
            var sourceTrackIdx = t.IsSubRow ? t.ParentTrackIndex : t.OriginalTrackIndex;

            if (!sourceIndexMap.TryGetValue(sourceTrackIdx, out var srcAudioIdx))
                continue;   // safety: skip if index not found

            var format = t.Format.ToLowerInvariant();

            sb.Append($" -map 0:a:{srcAudioIdx}");

            if (format == "keep" || string.IsNullOrWhiteSpace(format))
            {
                sb.Append($" -c:a:{outIdx} copy");
            }
            else
            {
                sb.Append($" -c:a:{outIdx} {format}");

                var br = t.BitRate;
                if (!string.IsNullOrWhiteSpace(br) &&
                    !br.Equals("Keep", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append($" -b:a:{outIdx} {br}k");
                }

                // ── Width / channel downmix ───────────────────────────
                // Width = "5.1"    → -ac:a:N 6   (ffmpeg outputs 6 channels)
                // Width = "Stereo" → -ac:a:N 2   (ffmpeg outputs 2 channels)
                //                    -af:a:N aresample=matrix_encoding=dplii
                //                    (Pro Logic II encode preserves surround
                //                     information in the stereo downmix —
                //                     much better than a plain fold-down)
                // Width = "Keep"   → no -ac or -af flags (source layout kept)
                //
                // Note: ffmpeg handles the actual downmix automatically when
                // -ac sets a lower channel count than the source. The aresample
                // filter is layered on top only for the Stereo case to improve
                // downmix quality. 7.1 → 5.1 via -ac 6 is also automatic and
                // clean — ffmpeg folds the side channels into surrounds with
                // proper level compensation.
                var width = t.Width;
                if (width.Equals("5.1", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append($" -ac:a:{outIdx} 6");
                }
                else if (width.Equals("Stereo", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append($" -ac:a:{outIdx} 2");
                    sb.Append($" -af:a:{outIdx} aresample=matrix_encoding=dplii");
                }
            }

            outIdx++;
        }
    }

    // ── Helper: check if indexes are already in ascending order ───────
    // Returns true if the sequence is already sorted ascending.
    // If true, no --track-order argument is needed.
    // e.g. [1, 2, 3] → true (no reorder needed)
    //      [1, 3, 2] → false (user reordered, add --track-order)
    //
    // This is the C# equivalent of IsAlphabaticOrder() in the original,
    // but works on integers directly rather than converting to a char array.
    public static bool IsAscendingOrder(IEnumerable<int> indexes)
    {
        // Convert to list so we can compare adjacent elements
        var list = indexes.ToList();
        for (int i = 1; i < list.Count; i++)
        {
            if (list[i] < list[i - 1]) return false;
        }
        return true;
    }
}
