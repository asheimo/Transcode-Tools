# Part 7: HDR, Dolby Vision, and Special Cases

This page covers the source types that need special handling — HDR variants, Dolby Vision, and interlaced video — and the visual indicators the app uses to flag them. Most of the time, the app does the right thing automatically; this page exists so you understand *what* it's doing and *why*, especially when output behavior surprises you.

If you just want a quick reference for the colored highlights you see in Transcode's video panel, jump to the [summary table at the end](#summary-of-visual-indicators).

## 7.1 A Quick Primer on the Formats

Three terms come up constantly in this section. Worth a one-paragraph each:

**HDR (High Dynamic Range)** is a broad term covering several specific formats. All of them describe how brightness and color are encoded so a compatible display can render a wider range than standard SDR (Standard Dynamic Range). The differences between HDR formats are about *how the metadata works*, not the underlying images.

**HDR10** is the baseline open standard. It uses **static metadata** — one set of brightness and color hints for the entire film. Every HDR display supports it. From an encoding perspective, HDR10 is the easy case because the metadata is small, fixed, and travels with the file as a side-channel.

**HDR10+** is an evolution that adds **dynamic metadata** — per-scene or per-frame brightness hints that let displays adapt as the content changes. Visually superior to HDR10 on capable displays, but the dynamic metadata has to be preserved across encoding, which is where things get tricky.

**Dolby Vision (DoVi)** is a proprietary HDR format that also uses dynamic metadata, but it's structured differently from HDR10+. DoVi metadata is embedded as an **RPU (Reference Picture Unit) layer** inside the video stream itself rather than carried as a side-channel. This makes DoVi much more demanding on encoders — you can't just copy metadata across; you'd have to re-encode the RPU layer, which is something only Dolby's own encoders are licensed to do.

**Interlaced video** isn't HDR-related but shows up in the same color-coded indicators. Interlaced sources alternate odd and even scan lines per frame, a holdover from CRT television. Modern displays expect progressive (full-frame) video, so interlaced sources need to be **deinterlaced** before they look right.

With those out of the way, here's how the app handles each.

## 7.2 HDR10 — The Easy Case

HDR10 source files transcode normally. The app's NVENC and QSV pipelines preserve HDR10 static metadata cleanly without any special handling — no warnings, no color highlights, no special flags needed.

What the app does behind the scenes:

- ffprobe identifies HDR10 by reading the color primaries, transfer characteristics, and matrix coefficients in the source's video track
- The app passes these flags through to ffmpeg's encoder arguments (`-color_primaries bt2020`, `-color_trc smpte2084`, `-colorspace bt2020nc`)
- The mastering display and `MaxCLL`/`MaxFALL` values are read by ffmpeg's decoder and written by its encoder. On NVIDIA this needs ffmpeg 8.0 or newer; with an older one the output is still HDR10, but without those values

You don't see any UI indicator for HDR10 because there's nothing actionable. The file gets transcoded with the right settings, the output plays as HDR10 on compatible displays, done.

The one caveat: 10-bit HDR10 sources require a 10-bit output. The app's HEVC output is always 10-bit, so leave **Output Format** on `hevc (default)` for HDR sources. H.264 output isn't suitable for them.

Burning a subtitle into an HDR source also costs some quality. The output is still 10-bit HDR, but the picture passes through 8-bit while the subtitle is drawn, which can show as banding in skies and dark scenes. Keeping the subtitle as its own track avoids it.

## 7.3 HDR10+ — Detected, Not Yet Preserved

Sources with HDR10+ dynamic metadata get a **blue highlight** on the Track Info column in the video panel.

The blue highlight is a **detection-only flag**. The app identifies HDR10+ at probe time so you know the source has it, but the dynamic metadata **does not currently pass through** the transcode. The output file will still be HDR — the underlying HDR10 layer is preserved — but the per-scene dynamic adjustments from the HDR10+ layer will be lost.

### Why HDR10+ doesn't pass through

HDR10+ dynamic metadata is carried in **SEI (Supplemental Enhancement Information) messages** inside the video stream. Preserving it across a transcode requires:

1. Reading the SEI messages from the source
2. Re-injecting them into the output at the correct frame positions

ffmpeg can read HDR10+ SEI metadata, but the standard hardware encoders (NVENC, QSV) don't have a clean path for re-injecting it during encode. Software encoding (x265) has better support, but the app doesn't currently use software encoding.

This is on the [active backlog](https://github.com/asheimo/Transcode-Tools/issues) — it's a known limitation, not a "we don't care" decision.

### What to do with HDR10+ sources today

You have three practical options:

1. **Accept the loss.** Transcode normally; you keep the HDR10 base layer (which is genuinely good) and lose only the dynamic-metadata refinement. On most displays, the visible difference is small.
2. **Remux only.** If keeping HDR10+ matters more than disk space, skip the transcode step and just remux the source. mkvmerge preserves everything in the video stream including HDR10+ SEI messages.
3. **Wait for it.** When HDR10+ passthrough lands in the app, you'll be able to re-transcode from your archive masters at that point.

The blue highlight is a heads-up, not a problem. You're free to transcode HDR10+ sources — just know what's being preserved and what isn't.

## 7.4 Dolby Vision — Copy-Only

Sources with Dolby Vision get an **amber highlight** on the Track Info column. This is more consequential than the blue HDR10+ flag because DoVi triggers an automatic behavior change.

When a DoVi source is loaded, the **Output Format dropdown is locked to `copy (DoVi)`** and hardware acceleration is bypassed for that file. The transcode side effectively becomes a remux — the video stream is stream-copied to the output without re-encoding, while audio decisions still apply normally. Subtitles are all kept, and can't be burned in.

### Why DoVi can only be copied

Dolby Vision metadata is embedded as an RPU layer inside the video bitstream. Re-encoding the video means decoding it, which strips the RPU, and the standard hardware encoders (NVENC, QSV) have no path to reconstruct or preserve that layer. Even the Dolby tools that *can* manipulate RPU layers are licensed software with strict distribution restrictions.

So the app makes a pragmatic choice: when DoVi is detected, don't try to re-encode. Copy the video as-is, do the audio work normally, and produce an output that preserves DoVi at the cost of not getting any video file size reduction.

### What this means for your workflow

A DoVi transcode produces a file that's **almost the same size** as the source — because the video portion is unchanged. You're getting:

- Whatever audio re-encoding decisions you made (e.g., TrueHD Atmos → EAC3 640 kbps)
- A smaller file than the source if you dropped or converted audio tracks
- *No* video file size reduction (since video isn't re-encoded)

If file size matters more to you than DoVi preservation, you have two options:

1. **Remove the DoVi metadata** with an external tool (like dovi_tool), producing an HDR10-only source. Then transcode that as a normal HDR10 file.
2. **Accept the DoVi Copy path.** You're still saving space on audio; you just don't shrink the video.

Most users with DoVi sources are folks who care specifically about DoVi, in which case the Copy behavior is exactly what they want. Power users who'd rather have smaller files take the dovi_tool path.

### Why hardware acceleration is bypassed for DoVi

The Copy path doesn't need the GPU at all — there's no decoding or encoding happening. The app builds a much simpler ffmpeg command for DoVi files (essentially `-i input.mkv -c:v copy -c:a ... -c:s copy output.mkv`) without the `-hwaccel cuda` or `-hwaccel qsv` flags. This is intentional and correct — invoking hardware acceleration for a stream copy would do nothing useful and potentially cause issues.

You'll see this reflected in the [View Command](04-Transcode-Workflow) output: DoVi files have shorter, simpler commands than typical HDR10 transcodes.

## 7.5 Interlaced Sources — Auto-Deinterlace

Interlaced sources get a **purple highlight** on the Track Info column, and the app automatically inserts a deinterlace filter into the encode pipeline.

### What gets added

The exact filter depends on your GPU vendor:

- **NVIDIA:** `yadif_cuda=mode=1` is added to the filter chain. yadif is "yet another deinterlacing filter," and `mode=1` doubles the frame rate (every field becomes its own progressive frame) for the smoothest motion.
- **Intel:** `vpp_qsv` gets `deinterlace=2` added to its options. Mode 2 is QSV's adaptive ADI (Advanced De-Interlacing) algorithm.

Both produce progressive output suitable for modern displays. The frame rate doubling means a 1080i60 source becomes 1080p60, not 1080p30 — preserving the original motion smoothness rather than throwing away half the temporal information.

### When the Notice column appears

For an interlaced file, a **Notice** column reading "Interlaced" appears in the video table. It disappears when you switch to a file that isn't.

The notice is informational — there's no checkbox to toggle deinterlace on or off. Interlaced sources will be deinterlaced; that's the right behavior 99% of the time. (Edge cases where you'd want to preserve interlacing — historical archival, broadcast workflows — aren't supported by this app and aren't its target use.)

### What kinds of sources are interlaced

You'll mostly see interlaced sources in:

- Old TV shows (anything pre-2010 broadcast TV is likely interlaced)
- DVD rips of TV content
- DVD rips of older films (some were authored interlaced even when shot progressive)
- Camcorder footage from the 1990s and early 2000s

Modern Blu-rays and streaming content are virtually always progressive, so you'll see the purple highlight rarely on contemporary content.

## 7.6 Combining Special Cases

What happens when a single source has multiple special-case flags?

**HDR10+ + DoVi (the same file):** Some discs ship with both. DoVi takes precedence — the file is locked to Copy, and HDR10+ metadata also passes through (since the whole video stream is copied). The blue highlight shows instead of the amber, but Track Info ends in `[DoVi]` and the Output Format is `copy (DoVi)`.

**HDR + Interlaced:** Theoretically possible but very rare in real-world content. The deinterlace filter is added to the pipeline; the HDR metadata still passes through. The purple highlight shows; HDR is handled silently.

**Interlaced + DoVi:** Almost never happens (DoVi content is uniformly progressive). If you somehow had it, DoVi's Copy behavior would take precedence — you'd get an interlaced output preserving the DoVi layer. (You probably want a different source in this case.)

The decision tree the app uses:

1. Is it Dolby Vision? → Copy mode, no hardware accel, no filters
2. Otherwise: standard transcode pipeline with deinterlace if applicable, HDR10 metadata passthrough if applicable

## Summary of Visual Indicators

Quick reference for the colored highlights you see in the video panel's Track Info column:

| Color | What it means | App behavior | Your action |
|---|---|---|---|
| **Purple** | Interlaced source | Deinterlaced automatically (yadif_cuda or vpp_qsv) | None — handled automatically |
| **Amber** | Dolby Vision detected | Format locked to Copy; hardware acceleration bypassed | Decide if you want to keep DoVi (default) or strip it externally for smaller files |
| **Blue** | HDR10+ detected | Standard transcode; HDR10 base layer preserved; HDR10+ dynamic metadata lost | Heads-up only; consider remux-only if HDR10+ preservation matters |
| *(none)* | HDR10 (or SDR) | Standard transcode; HDR10 metadata passes through | None |

These indicators appear in Transcode only. Remux always copies the video, so nothing is lost there.

## What's Next

- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting)** — When a special-case file produces unexpected output, the logs are the first stop.
- **[Encode Preferences](06c-Preferences-Encode)** — The quality settings your encodes use.
