// ============================================================
// FfprobeService.cs
// ------------------------------------------------------------
// Runs ffprobe against a media file and parses the JSON output
// into the six track model types used by the UI.
//
// ffprobe is part of the FFmpeg toolset and can report detailed
// information about every stream (track) in a media file.
// We ask it for JSON output, which is easy to parse in .NET 8
// using System.Text.Json (the same library used in AppSettings).
//
// WHY A SEPARATE CLASS?
// Keeping all ffprobe logic here means MainWindow.xaml.cs only
// needs to call one method and hand back the results — the same
// separation-of-concerns pattern used in the original VB.NET app
// where ffprobe logic lived in a dedicated module.
// ============================================================

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace TranscodeTools;

// "static" class — no instances are created. All methods are called
// directly on the class, e.g. FfprobeService.ProbeFileAsync(...)
// In VB.NET: Module FfprobeService
public static class FfprobeService
{
    // ── Public result type ────────────────────────────────────────────
    // A simple container that holds all six track lists returned from
    // one ffprobe call. Using a record means we get equality, ToString,
    // and immutability for free — good for a data-only return type.
    // In VB.NET: a Structure or Class with six List properties.
    public record ProbeResult(
        List<RemuxVideoTrack>        RemuxVideo,
        List<RemuxAudioTrack>        RemuxAudio,
        List<RemuxSubtitleTrack>     RemuxSubtitle,
        List<TranscodeVideoTrack>    TranscodeVideo,
        List<TranscodeAudioTrack>    TranscodeAudio,
        List<TranscodeSubtitleTrack> TranscodeSubtitle,
        string                       Duration
    );

    // ── Main entry point ──────────────────────────────────────────────
    // Runs ffprobe on the given file and returns populated track lists.
    //
    // "async Task<T>" is the C# equivalent of an Async Function in VB.NET
    // that returns a value. "await" lets other UI work happen while ffprobe
    // runs — the window won't freeze.
    //
    // Throws InvalidOperationException if ffprobe path is not configured.
    // Throws Exception (from Process or JSON) if something goes wrong.
    public static async Task<ProbeResult> ProbeFileAsync(string filePath)
    {
        // Arguments explained:
        //   -show_streams       — include one entry per stream (track)
        //   -show_format        — include container-level info
        var stdout = await RunAsync("-show_streams -show_format", filePath);
        return ParseProbeOutput(stdout);
    }

    // ── Join check ────────────────────────────────────────────────────
    // What JoinCheck compares between the parts of a joined title: each
    // video, audio and subtitle track, with the video's setup data.
    internal static async Task<List<JoinTrack>> ProbeJoinTracksAsync(string filePath)
    {
        var root = JsonNode.Parse(await RunAsync("-show_streams -show_data", filePath))!;
        return (root["streams"]?.AsArray() ?? [])
            .OfType<JsonNode>()
            .Where(s => s["codec_type"]?.GetValue<string>() is "video" or "audio" or "subtitle")
            .Select(s => new JoinTrack(
                Index:      s["index"]!.GetValue<int>(),
                Type:       s["codec_type"]!.GetValue<string>(),
                Format:     BuildAudioFormatLabel(s),
                Profile:    s["profile"]?.GetValue<string>() ?? "",
                Level:      s["level"]?.GetValue<int>() ?? 0,
                Size:       BuildResolution(s),
                FrameRate:  FramesPerSecond(s),
                Interlaced: s["field_order"]?.GetValue<string>() is not (null or "progressive" or "unknown"),
                Channels:   s["channels"]?.GetValue<int>() ?? 0,
                Layout:     BuildChannelLayout(s),
                SampleRate: s["sample_rate"]?.GetValue<string>() ?? "",
                Language:   s["tags"]?["language"]?.GetValue<string>() ?? "",
                Setup:      ParseDump(s["extradata"]?.GetValue<string>())))
            .ToList();
    }

    // The file's chapters, in order.
    internal static async Task<List<Chapter>> ProbeChaptersAsync(string filePath)
    {
        static double Time(JsonNode chapter, string name) =>
            double.Parse(chapter[name]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture);

        var root = JsonNode.Parse(await RunAsync("-show_chapters", filePath))!;
        return (root["chapters"]?.AsArray() ?? [])
            .OfType<JsonNode>()
            .OrderBy(chapter => Time(chapter, "start_time"))
            .Select((chapter, i) => new Chapter(
                chapter["tags"]?["title"]?.GetValue<string>() ?? $"Chapter {i + 1:00}",
                Time(chapter, "start_time"),
                Time(chapter, "end_time") - Time(chapter, "start_time")))
            .ToList();
    }

    // The first packet of the file's video.
    internal static async Task<byte[]> ProbeFirstVideoPacketAsync(string filePath)
    {
        var root = JsonNode.Parse(await RunAsync(
            "-select_streams v:0 -show_packets -show_data -read_intervals \"%+#1\"", filePath))!;
        return ParseDump(root["packets"]?.AsArray().FirstOrDefault()?["data"]?.GetValue<string>());
    }

    // The times, in seconds, of the video's start points (pictures stored
    // whole) between two times. ffprobe goes straight to the first.
    internal static async Task<List<double>> ProbeStartPointsAsync(string filePath, double from, double to)
    {
        var interval = string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{Math.Max(0, from):0.###}%{Math.Max(0, to):0.###}");
        var root = JsonNode.Parse(await RunAsync(
            $"-select_streams v:0 -show_entries packet=pts_time,flags -read_intervals \"{interval}\"", filePath))!;
        return (root["packets"]?.AsArray() ?? [])
            .OfType<JsonNode>()
            .Where(packet => packet["flags"]?.GetValue<string>().StartsWith('K') == true && packet["pts_time"] != null)
            .Select(packet => double.Parse(packet["pts_time"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture))
            .Order()
            .ToList();
    }

    // The file's length in seconds.
    internal static async Task<double> ProbeDurationAsync(string filePath) =>
        DurationSeconds(JsonNode.Parse(await RunAsync("-show_format", filePath))!);

    // The bytes of an ffprobe data dump. A line is an offset, up to 16 bytes
    // in hex, then the same bytes as text:
    //   00000010: 1012 1616 1616 1616 1a18 1a1a 1a1a 1a1a  ................
    private static byte[] ParseDump(string? dump) =>
        Convert.FromHexString(string.Concat((dump ?? "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Substring(10, 40).Replace(" ", ""))));

    // Runs ffprobe on the file and returns its JSON.
    private static async Task<string> RunAsync(string what, string filePath)
    {
        var ffprobePath = AppSettings.Instance.FFprobe_Path;

        if (string.IsNullOrWhiteSpace(ffprobePath))
            throw new InvalidOperationException(
                "FFprobe path is not set.\nPlease configure it in Preferences.");

        // ── Build the ffprobe command ─────────────────────────────────
        // Arguments explained:
        //   -v quiet            — suppress all log output except our result
        //   -print_format json  — output as JSON (easy to parse)
        //   "<filePath>"        — the file to probe
        var args = $"-v quiet -print_format json {what} \"{filePath}\"";

        // ── Run ffprobe and capture output ────────────────────────────
        // ProcessStartInfo configures how to launch the external process.
        // RedirectStandardOutput lets us read its stdout in code.
        // UseShellExecute must be false to redirect streams.
        // CreateNoWindow stops a console window flashing on screen.
        var psi = new ProcessStartInfo
        {
            FileName               = ffprobePath,
            Arguments              = args,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };

        using var process = new Process { StartInfo = psi };
        process.Start();

        // ReadToEndAsync reads all stdout without blocking the UI thread.
        // We read stderr too so we can report it if something goes wrong.
        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();

        // WaitForExitAsync is the async version of WaitForExit().
        // The CancellationToken.None means we don't support cancellation
        // for now — we'll add that in Step 6 (the run processing window).
        await process.WaitForExitAsync(CancellationToken.None);

        if (process.ExitCode != 0)
            throw new Exception(
                $"ffprobe exited with code {process.ExitCode}.\n{stderr}".Trim());

        if (string.IsNullOrWhiteSpace(stdout))
            throw new Exception("ffprobe returned no output. Check the file path.");

        return stdout;
    }

    // ── JSON parser ───────────────────────────────────────────────────
    // Converts the raw ffprobe JSON string into six typed track lists.
    //
    // We use JsonNode (the dynamic/tree-based API) rather than a rigid
    // deserialise-to-class approach, because ffprobe JSON structure varies
    // between file types and we only need specific fields.
    // This is similar to using a Dictionary in VB.NET to read JSON
    // without pre-defining every possible key.
    private static ProbeResult ParseProbeOutput(string json)
    {
        var remuxVideo      = new List<RemuxVideoTrack>();
        var remuxAudio      = new List<RemuxAudioTrack>();
        var remuxSubtitle   = new List<RemuxSubtitleTrack>();
        var transcodeVideo  = new List<TranscodeVideoTrack>();
        var transcodeAudio  = new List<TranscodeAudioTrack>();
        var transcodeSubtitle = new List<TranscodeSubtitleTrack>();

        // JsonNode.Parse returns a nullable node — the ! asserts it's not null.
        // If the JSON is malformed this will throw, which is fine — the caller
        // will catch it and show an error message.
        var root    = JsonNode.Parse(json)!;
        var streams = root["streams"]?.AsArray();

        if (streams == null) return new ProbeResult(
            remuxVideo, remuxAudio, remuxSubtitle,
            transcodeVideo, transcodeAudio, transcodeSubtitle,
            "");

        var seconds       = DurationSeconds(root);
        var hasMixedRates = root["format"]?["tags"]?[JoinCheck.RatesTag] != null;

        foreach (var stream in streams)
        {
            if (stream == null) continue;

            // "codec_type" is the key field: "video", "audio", or "subtitle"
            var codecType = stream["codec_type"]?.GetValue<string>() ?? "";

            // stream_index is the raw ffprobe index used for mkvmerge/ffmpeg args
            var streamIndex = stream["index"]?.GetValue<int>() ?? 0;

            switch (codecType)
            {
                case "video":
                    remuxVideo.Add(ParseRemuxVideo(stream, streamIndex));
                    transcodeVideo.Add(ParseTranscodeVideo(stream, streamIndex, seconds, hasMixedRates));
                    break;

                case "audio":
                    remuxAudio.Add(ParseRemuxAudio(stream, streamIndex));
                    transcodeAudio.Add(ParseTranscodeAudio(stream, streamIndex));
                    break;

                case "subtitle":
                    remuxSubtitle.Add(ParseRemuxSubtitle(stream, streamIndex));
                    transcodeSubtitle.Add(ParseTranscodeSubtitle(stream, streamIndex));
                    break;

                // Data/attachment streams (e.g. fonts embedded in MKV) are skipped
            }
        }

        return new ProbeResult(
            remuxVideo, remuxAudio, remuxSubtitle,
            transcodeVideo, transcodeAudio, transcodeSubtitle,
            DurationLabel(seconds));
    }

    // ── Per-track parsers ─────────────────────────────────────────────
    // Each method reads the relevant fields from one ffprobe stream node.
    // Helper methods at the bottom handle the awkward bits (FPS, bitrate, etc.)

    private static RemuxVideoTrack ParseRemuxVideo(JsonNode s, int index)
    {
        // "disposition" holds flags like default/forced set in the container
        var disposition = s["disposition"];

        return new RemuxVideoTrack
        {
            OriginalTrackIndex = index,
            VideoFormat        = s["codec_name"]?.GetValue<string>() ?? "",
            Resolution         = BuildResolution(s),
            Fps                = BuildFps(s),
            BitDepth           = BuildBitDepth(s),
            IsDefault          = disposition?["default"]?.GetValue<int>() == 1
        };
    }

    private static TranscodeVideoTrack ParseTranscodeVideo(JsonNode s, int index, double seconds, bool hasMixedRates)
    {
        var codec      = s["codec_name"]?.GetValue<string>() ?? "";
        var resolution = BuildResolution(s);
        var fps        = BuildFps(s);

        // field_order: "tt" (top-first) or "bb" (bottom-first) are true interlaced.
        // "tb" and "bt" are mixed — also treated as interlaced for safety.
        // "progressive" or absent means no deinterlacing needed.
        var fieldOrder   = s["field_order"]?.GetValue<string>() ?? "";
        var isInterlaced = fieldOrder.Equals("tt", StringComparison.OrdinalIgnoreCase) ||
                           fieldOrder.Equals("bb", StringComparison.OrdinalIgnoreCase) ||
                           fieldOrder.Equals("tb", StringComparison.OrdinalIgnoreCase) ||
                           fieldOrder.Equals("bt", StringComparison.OrdinalIgnoreCase);

        // Map the raw resolution (e.g. "1920x1080") to the nearest dropdown item.
        // We extract the height and match it to a known "p" value.
        // If the height doesn't match a known item, fall back to "Keep".
        var height          = s["height"]?.GetValue<int>() ?? 0;
        var resolutionItem  = height switch
        {
            480  => "480p",
            720  => "720p",
            1080 => "1080p",
            2160 => "2160p",
            _    => "Keep"
        };

        // ── HDR color metadata ────────────────────────────────────────
        // ffprobe exposes color_primaries, color_transfer, color_space as
        // top-level stream fields. These are passed through verbatim to
        // ffmpeg's color flags so HDR10/HLG metadata survives the encode.
        var colorPrimaries = s["color_primaries"]?.GetValue<string>() ?? "";
        var colorTransfer  = s["color_transfer"]?.GetValue<string>()  ?? "";
        var colorSpace     = s["color_space"]?.GetValue<string>()     ?? "";

        // ── Dolby Vision detection ────────────────────────────────────
        // DoVi RPU data appears as a side_data_list entry whose
        // side_data_type is "DOVI configuration record".
        // If found, the stream must be copied — NVENC cannot preserve the RPU.
        var hasDoVi      = false;
        var hasHdr10Plus = false;
        var sideDataList = s["side_data_list"]?.AsArray();
        if (sideDataList != null)
        {
            foreach (var entry in sideDataList)
            {
                if (entry == null) continue;
                var sideType = entry["side_data_type"]?.GetValue<string>() ?? "";

                if (sideType.Equals("DOVI configuration record",
                        StringComparison.OrdinalIgnoreCase))
                {
                    hasDoVi = true;
                }
                else if (sideType.Equals("HDR Dynamic Metadata",
                        StringComparison.OrdinalIgnoreCase))
                {
                    // HDR10+ dynamic per-frame metadata detected.
                    // Passthrough is shelved pending external tool pipeline.
                    // Flag only — no functional effect on the encode command.
                    hasHdr10Plus = true;
                }
            }
        }

        // ── Frame count ───────────────────────────────────────────────
        // Set against the frames the file's length and rate call for. A few
        // interlaced files store each half of a picture on its own, which
        // counts about double. A count that fits neither was left by a longer
        // film this clip was cut from, and is not used; nor is any count when
        // the length or rate is unknown. With mixed rates only the first is
        // known, so a count that doesn't fit it is still used.
        long.TryParse(GetNumberOfFrames(s), out var frames);
        var ratio          = frames / (seconds * FramesPerSecond(s));
        var storedAsFields = ratio is > 1.5 and < 2.1;
        if (!storedAsFields && !hasMixedRates && !(ratio < 1.05)) frames = 0;

        // TrackInfo label — append [DoVi] so the user can see it in the table.
        // Interlaced is shown under the video table, not in TrackInfo.
        var trackInfo = $"Video: {codec} {resolution} @ {fps} {BuildBitDepth(s)}".TrimEnd() +
                        (hasDoVi ? " [DoVi]" : "");

        // OutputFormat — locked to "copy (DoVi)" when DoVi is present;
        // otherwise default to hevc_nvenc.
        var outputFormat = hasDoVi ? TranscodeVideoTrack.DoViFormat : TranscodeVideoTrack.HevcFormat;

        return new TranscodeVideoTrack
        {
            OriginalTrackIndex = index,
            CodecName      = codec,
            SourceBitDepth = SourceBitDepth(s) ?? 8,
            SourceWidth    = s["width"]?.GetValue<int>() ?? 0,
            SourceHeight   = height,
            SourceFrames   = frames,
            StoredAsFields = storedAsFields,
            SourceSeconds  = seconds,
            HasMixedRates  = hasMixedRates,
            ColorPrimaries = colorPrimaries,
            ColorTransfer  = colorTransfer,
            ColorSpace     = colorSpace,
            HasDoVi        = hasDoVi,
            IsInterlaced   = isInterlaced,
            HasHdr10Plus   = hasHdr10Plus,
            TrackInfo      = trackInfo,
            Resolution     = resolutionItem,
            OutputFormat   = outputFormat,
            FrameRate      = fps,
            Preset         = AppSettings.Instance.DefaultPreset
        };
    }

    private static RemuxAudioTrack ParseRemuxAudio(JsonNode s, int index)
    {
        var disposition = s["disposition"];
        var tags        = s["tags"];

        return new RemuxAudioTrack
        {
            OriginalTrackIndex = index,
            AudioFormat        = BuildAudioFormatLabel(s),
            Width              = BuildChannelLayout(s),
            BitRate            = BuildBitRate(s),
            Language           = tags?["language"]?.GetValue<string>() ?? "",
            Title              = tags?["title"]?.GetValue<string>()    ?? "",
            IsDefault          = disposition?["default"]?.GetValue<int>() == 1,
            IsSelected         = false   // user has to select which they want
        };
    }

    private static TranscodeAudioTrack ParseTranscodeAudio(JsonNode s, int index)
    {
        var tags     = s["tags"];
        var codec    = s["codec_name"]?.GetValue<string>() ?? "";
        var profile  = s["profile"]?.GetValue<string>()    ?? "";
        var format   = BuildAudioFormatLabel(s);
        var channels = BuildChannelLayout(s);
        var bitrate  = BuildBitRate(s);
        var lang     = tags?["language"]?.GetValue<string>() ?? "";

        // ── Source channel count ──────────────────────────────────────
        // Read the raw integer channel count (e.g. 2, 6, 8) for use by
        // AvailableWidths — determines whether 5.1 and/or Stereo downmix
        // options are offered. "channels" in the JSON is always an integer.
        var sourceChannels = s["channels"]?.GetValue<int>() ?? 0;

        // ── Source bitrate ────────────────────────────────────────────
        // Used by AvailableBitRates to enforce the lossy source ceiling.
        // BuildBitRate already parsed this to a Kbps string; re-parse as
        // int here so the model can do numeric comparisons. 0 = unknown/
        // lossless (treated as uncapped in AvailableBitRates).
        int.TryParse(bitrate, out var sourceBitRateKbps);

        // ── Lossless detection ────────────────────────────────────────
        // Determines whether the + expander is shown in the UI and whether
        // the Format/BitRate dropdowns are locked on the parent row.
        // TrueHD (with or without Atmos), DTS-HD MA, DTS:X, FLAC, and all
        // PCM variants are considered lossless. All other codecs are lossy.
        var isLossless = codec.Equals("truehd", StringComparison.OrdinalIgnoreCase)
            || codec.Equals("flac", StringComparison.OrdinalIgnoreCase)
            || codec.StartsWith("pcm_", StringComparison.OrdinalIgnoreCase)
            || (codec.Equals("dts", StringComparison.OrdinalIgnoreCase) &&
                (profile.Contains("DTS-HD MA", StringComparison.OrdinalIgnoreCase) ||
                 profile.Contains("DTS:X",     StringComparison.OrdinalIgnoreCase)));

        return new TranscodeAudioTrack
        {
            OriginalTrackIndex  = index,
            IsLossless          = isLossless,
            SourceChannels      = sourceChannels,
            // Lossless tracks report no meaningful bitrate — leave 0 so
            // AvailableBitRates treats them as uncapped.
            SourceBitRateKbps   = isLossless ? 0 : sourceBitRateKbps,
            TrackInfo           = $"Audio: {format} {channels} {bitrate}Kbps [{lang}]".Trim(),
            // All three dropdowns default to "Keep" — meaning copy without re-encoding.
            // The user changes these only if they want to transcode a specific track.
            Format    = "Keep",
            Width     = "Keep",
            BitRate   = "Keep"
        };
    }

    private static RemuxSubtitleTrack ParseRemuxSubtitle(JsonNode s, int index)
    {
        var disposition = s["disposition"];
        var tags        = s["tags"];

        return new RemuxSubtitleTrack
        {
            OriginalTrackIndex = index,
            SubtitleFormat     = s["codec_name"]?.GetValue<string>() ?? "",
            Language           = tags?["language"]?.GetValue<string>() ?? "",
            Title              = tags?["title"]?.GetValue<string>()    ?? "",
            // Frame count is stored as a MakeMKV tag, not a top-level field.
            // Try "NUMBER_OF_FRAMES-eng" first, then "NUMBER_OF_FRAMES" without
            // the language suffix — matching exactly what the original app did.
            FrameCount         = GetNumberOfFrames(s),
            IsDefault          = disposition?["default"]?.GetValue<int>() == 1,
            IsForced           = disposition?["forced"]?.GetValue<int>()  == 1,
            IsSelected         = false   // user has to select which they want
        };
    }

    // Subtitle formats stored as pictures. Only these can be burned: ffmpeg's
    // overlay draws nothing for a text subtitle, and gives no error.
    private static readonly HashSet<string> PictureSubtitles = new(StringComparer.OrdinalIgnoreCase)
    {
        "hdmv_pgs_subtitle", "dvd_subtitle", "dvb_subtitle", "xsub",
    };

    private static TranscodeSubtitleTrack ParseTranscodeSubtitle(JsonNode s, int index)
    {
        var disposition = s["disposition"];
        var tags        = s["tags"];
        var codec       = s["codec_name"]?.GetValue<string>() ?? "";
        var lang        = tags?["language"]?.GetValue<string>() ?? "";

        return new TranscodeSubtitleTrack
        {
            OriginalTrackIndex = index,
            TrackInfo  = $"Subtitle: {codec} [{lang}]".Trim(),
            FrameCount = GetNumberOfFrames(s),
            IsDefault  = disposition?["default"]?.GetValue<int>() == 1,
            IsForced   = disposition?["forced"]?.GetValue<int>()  == 1,
            Burn       = false,  // user sets this manually
            BurnEnabled = PictureSubtitles.Contains(codec)
        };
    }

    // ── Field builder helpers ─────────────────────────────────────────

    // Reads a track's frame count from the tags MakeMKV and mkvmerge write.
    // Tries "NUMBER_OF_FRAMES-eng" first, then "NUMBER_OF_FRAMES" without
    // the language suffix, matching the original VB.NET app's behaviour.
    // If neither is present, returns an empty string.
    private static string GetNumberOfFrames(JsonNode s)
    {
        var tags = s["tags"];
        if (tags == null) return "";

        // Try with language suffix first
        var withSuffix = tags["NUMBER_OF_FRAMES-eng"]?.GetValue<string>();
        if (!string.IsNullOrEmpty(withSuffix)) return withSuffix;

        // Fall back to without suffix
        return tags["NUMBER_OF_FRAMES"]?.GetValue<string>() ?? "";
    }

    // Builds "1920x1080" from width/height fields.
    // Returns empty string if either dimension is missing.
    private static string BuildResolution(JsonNode s)
    {
        var w = s["width"]?.GetValue<int>();
        var h = s["height"]?.GetValue<int>();
        return (w.HasValue && h.HasValue) ? $"{w}x{h}" : "";
    }

    // The bit depth from pix_fmt, whose name ends with it when it isn't 8:
    // "yuv420p" is 8-bit, "yuv420p10le" 10-bit. Null when it isn't known.
    private static int? SourceBitDepth(JsonNode s)
    {
        var pixFmt = s["pix_fmt"]?.GetValue<string>() ?? "";
        if (pixFmt.Length == 0) return null;

        var depth = Regex.Match(pixFmt, @"p0?(\d+)(le|be)$");
        return depth.Success ? int.Parse(depth.Groups[1].Value) : 8;
    }

    private static string BuildBitDepth(JsonNode s) =>
        SourceBitDepth(s) is { } depth ? $"{depth}-bit" : "";

    // Builds a human-readable FPS string from avg_frame_rate.
    // ffprobe reports FPS as a fraction string e.g. "24000/1001".
    // We keep the fraction form to match the original app display.
    // If the fraction reduces to a clean integer (e.g. "25/1"), we
    // simplify it to just "25".
    private static string BuildFps(JsonNode s)
    {
        var raw = s["avg_frame_rate"]?.GetValue<string>() ?? "";
        if (string.IsNullOrEmpty(raw) || raw == "0/0") return "";

        // Try to simplify "25/1" → "25"
        var parts = raw.Split('/');
        if (parts.Length == 2 &&
            int.TryParse(parts[0], out var num) &&
            int.TryParse(parts[1], out var den) &&
            den != 0 && num % den == 0)
        {
            return (num / den).ToString();
        }

        return raw;
    }

    // avg_frame_rate as a number; 0 when there is none.
    private static double FramesPerSecond(JsonNode s)
    {
        var parts = (s["avg_frame_rate"]?.GetValue<string>() ?? "").Split('/');
        return parts.Length == 2 &&
               int.TryParse(parts[0], out var num) &&
               int.TryParse(parts[1], out var den) && den != 0
            ? (double)num / den
            : 0;
    }

    // Builds the audio format label. For DTS variants, ffprobe reports
    // "dts" as codec_name and the profile (DTS-HD MA, DTS:X) in
    // "profile". We combine them to match what the original app showed.
    private static string BuildAudioFormatLabel(JsonNode s)
    {
        var codec   = s["codec_name"]?.GetValue<string>() ?? "";
        var profile = s["profile"]?.GetValue<string>()   ?? "";

        // Only append profile for DTS since other codecs don't use it
        // in a way the original app showed. E.g. TrueHD doesn't need it.
        if (!string.IsNullOrEmpty(profile) &&
            codec.Equals("dts", StringComparison.OrdinalIgnoreCase))
        {
            return $"{codec} ({profile})";
        }

        return codec;
    }

    // Builds the channel layout string e.g. "5.1(side)", "7.1", "stereo".
    // ffprobe stores this in "channel_layout".
    private static string BuildChannelLayout(JsonNode s)
        => s["channel_layout"]?.GetValue<string>() ?? "";

    // Builds a Kbps bitrate string from the "bit_rate" field.
    // ffprobe reports bitrate in bits per second as a string (e.g. "3886080").
    // We convert to Kbps and round, matching the original app's display.
    private static string BuildBitRate(JsonNode s)
    {
        var raw = s["bit_rate"]?.GetValue<string>() ?? "";
        if (string.IsNullOrEmpty(raw)) return "";

        if (long.TryParse(raw, out var bps))
            return (bps / 1000).ToString();

        return "";
    }

    // The container's length in seconds, 0 when it names none. ffprobe stores
    // it as a decimal string in root["format"]["duration"].
    private static double DurationSeconds(JsonNode root)
    {
        var raw = root["format"]?["duration"]?.GetValue<string>() ?? "";
        return double.TryParse(raw, System.Globalization.NumberStyles.Any,
                   System.Globalization.CultureInfo.InvariantCulture, out var seconds)
            ? seconds
            : 0;
    }

    // A length as h:mm:ss (e.g. "1:54:23"); empty for none.
    private static string DurationLabel(double seconds)
    {
        if (seconds <= 0) return "";

        var ts = TimeSpan.FromSeconds(seconds);
        // Format as h:mm:ss — hours are not zero-padded, minutes and seconds are.
        return $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}";
    }
}
