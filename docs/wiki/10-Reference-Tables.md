# Part 10: Reference Tables

This page is a quick-reference companion to the rest of the guide. Useful when you remember "the bitrate ceiling for stereo was something" but don't want to read a whole workflow page to find it.

For full context, see the linked sections — this page is for lookup, not learning.

## 10.1 NVENC Flags (NVIDIA)

The preset and quality flags in [Encode Preferences](06c-Preferences-Encode) with NVIDIA selected. The default preset is `p5`, and the default flags are:

```
-cq 19 -spatial-aq 1 -aq-strength 10
```

### Reference

| Flag | Default | Valid range | What it does | When to change |
|---|---|---|---|---|
| `-preset` | `p5` | `p1`–`p7` | Speed/quality preset. Set with **Default Preset**, not in the flags. Lower = faster encode, lower quality. Higher = slower, higher quality. | `p4` or `p3` for bulk work where speed matters more than the last 5% of quality. `p7` for small batches of high-importance files. |
| `-cq` | `19` | `0`–`51` | Constant Quality target. Lower = higher quality and larger files; higher = lower quality and smaller files. | Raise to `21`–`23` for smaller files at slight quality cost. Lower (e.g., `17`) is pixel-indistinguishable from 19 in testing — wastes bits. |
| `-spatial-aq` | `1` | `0` or `1` | Toggle spatial Adaptive Quantization. With AQ on, the encoder allocates more bits to detail-rich frame regions and fewer to flat areas. | Leave on. Disabling produces visibly worse output on most content. |
| `-aq-strength` | `10` | `1`–`15` | How aggressively spatial AQ shifts bits between regions. | `8`–`12` is the useful range. `10` is a sweet spot for keeping detail. |
| `-profile` | `main10` | — | 10-bit encoding (required for HDR sources; fine for the rest). Added by the app for 10-bit HEVC. | Can't be changed. |

### Optional flags worth knowing about

These aren't in the default but are commonly added:

| Flag | Purpose | Cost |
|---|---|---|
| `-rc-lookahead N` | Frames the encoder considers ahead when making rate decisions. Higher = better quality. Typical: `8`–`32`. | Small CPU cost; minor encode slowdown. |
| `-b_ref_mode middle` | Improves quality when B-frames are used. Generally a small win. | Negligible. |
| `-multipass fullres` | Two-pass encoding for higher quality at the same bitrate. | Roughly 2x slower. |
| `-rc vbr` / `-rc cbr` / `-rc constqp` | Override rate control mode. CQ already sets this implicitly; only override if you have a specific use case. | Depends. |

### Hardware ceiling notes

NVENC silicon evolves with each GPU generation. Sharpness vs. source on an RTX 3060 is roughly 36% loss at any flag combination — that's the hardware ceiling, not a tuning issue. No flag combination will significantly improve it on a given card.

For full context on the NVENC pipeline, see [Encode Preferences](06c-Preferences-Encode).

## 10.2 QSV Flags (Intel)

The quality flags in [Encode Preferences](06c-Preferences-Encode) with Intel selected. The default preset is `medium`, and the default flags are:

```
-global_quality 23 -scenario 3 -mbbrc 1 -rdo 1 -adaptive_i 1 -adaptive_b 1
```

### Reference

| Flag | Default | Valid range | What it does | When to change |
|---|---|---|---|---|
| `-global_quality` | `23` | `1`–`51` | QSV's equivalent of NVENC's CQ. Activates ICQ (Intelligent Constant Quality) mode. Lower = higher quality, larger files. | Raise to `25`–`27` for smaller files. Lower (e.g., `20`) for higher quality at larger size. |
| `-scenario` | `3` | `0`–`8` | Tells the encoder what the video is for. `3` is "archive." | Leave on `3`. |
| `-mbbrc` | `1` | `0` or `1` | Macroblock-level bit rate control. Improves bit allocation within each frame. | Leave on. Disabling produces noticeably uneven quality. |
| `-rdo` | `1` | `0` or `1` | Rate-distortion optimization. Lets the encoder evaluate quality vs. file size more carefully when picking encoding decisions. | Leave on. |
| `-adaptive_i` | `1` | `0` or `1` | Adaptive I-frame placement. Encoder picks keyframe positions based on scene content rather than fixed intervals. | Leave on for typical content. |
| `-adaptive_b` | `1` | `0` or `1` | Adaptive B-frame placement. | Leave on. |

### Codec-specific flags

These aren't in the default but apply only to specific encoders:

| Flag | Encoder | Purpose | Notes |
|---|---|---|---|
| `-look_ahead N` | `h264_qsv` only | Adds lookahead in the encoder. | Not valid for HEVC. |
| `-look_ahead_depth N` | `hevc_qsv` | Lookahead depth for HEVC. | Requires `-extbrc 1` to be active. |
| `-extbrc 1` | both | Extended bitrate control. | Required by `-look_ahead_depth`. |

### About `-global_quality` and presets

`-global_quality` activates ICQ (Intelligent Constant Quality) mode, which **requires a preset to be set** in the [Default Preset dropdown](06c-Preferences-Encode). So don't choose **None** as the preset for a file.

### About the QSV color-range path

The app uses `vpp_qsv` (not `scale_qsv`) for color/format conversion because `scale_qsv` doesn't preserve limited-range pixel values during 8-bit→10-bit promotion — it produces washed-out blacks. The default vpp_qsv invocation:

```
-filter:v vpp_qsv=format=p010le:out_range=tv:scale_mode=hq
```

This is set automatically by the app; it isn't a flag you configure manually. Mentioned here because it explains a subtle quality difference vs. other QSV-based tools.

For full context on the QSV pipeline, see [Encode Preferences](06c-Preferences-Encode).

## 10.3 Audio Bitrate Options by Width

Bitrate ceilings depend on the **Width** (channel layout) you've chosen for an audio track. Set in the Audio panel during Transcode.

| Width | Allowed bitrates (kbps) |
|---|---|
| **Stereo** | 192, 256, 320, 384, 448, 640 |
| **5.1 (or higher)** | 192, 256, 320, 384, 448, 640, 1024, 1536 |

### Notes

- **768 kbps is intentionally absent** — it's a non-standard value that some decoders handle inconsistently.
- **Width is capped at the source's channel count.** You can't upmix a stereo source to 5.1 — the dropdown won't let you.
- **Lossy sources have their bitrate ceiling enforced.** You can't take a 384 kbps AC3 source and bump the output to 1536 kbps. There's no extra information to encode; you'd just be allocating more bits to lossy data.
- **Stereo downmix uses Dolby Pro Logic II.** When you downmix from 5.1+ to Stereo, the app automatically applies `-af aresample=matrix_encoding=dplii` so 5.1 receivers can decode it back to surround. Automatic; no checkbox.

For full context on audio decisions, see [Transcode Workflow → 4.5](04-Transcode-Workflow).

## 10.4 Subtitle Burn-In Format Support

With an NVIDIA GPU. Burning isn't available with Intel selected, or for Dolby Vision files.

| Format | Source | Can be burned? |
|---|---|---|
| **PGS** | Standard Blu-ray subtitle format. Image-based. | ✅ Yes |
| **VOBSUB** | Standard DVD subtitle format. Image-based. | ✅ Yes |
| **SRT** | Plain text subtitle format. Common for distribution. | ❌ Not yet |
| **ASS / SSA** | Advanced styled subtitles. Used in anime, fan subs. | ❌ Not yet |

For full context on burn-in including the timing fix and color-space handling, see [Transcode Workflow → 4.7](04-Transcode-Workflow).

## 10.5 Visual Indicators

Quick reference for the colored highlights and warnings used throughout the UI:

### Track Info column (Transcode's video panel)

| Color | Meaning | Action |
|---|---|---|
| Purple background | Interlaced source | Deinterlaced automatically |
| Amber background | Dolby Vision detected | Format locked to Copy; hardware acceleration bypassed |
| Blue background | HDR10+ detected | Standard transcode; HDR10 base preserved; HDR10+ dynamic metadata lost |
| (none) | HDR10 or SDR | Standard transcode; no special handling |

### Folder list and file tree

| Indicator | Meaning |
|---|---|
| Green background on a file | File has saved settings for the current mode |
| Red background on a file | Its saved settings can't be used until you save them again. Point at it to see why |
| Amber ⚠ icon next to a folder | Folder name is missing a `(YYYY)` year tag |
| Amber ⚠ icon next to a main title file | Main title filename is missing a `(YYYY)` year tag |
| Orange ⚠ icon next to a main title file | Its resolution label is wrong. Right-click → **Fix Resolution Label** |
| Amber ✓ checkmark next to a folder/file (Run window) | Output already exists in the destination directory |

### Transcode-specific warnings

| Indicator | Meaning |
|---|---|
| Preset field shown in amber | Saved settings file uses a different preset than your current default |
| Warning under the video table | The settings were saved for the other GPU vendor, or with different quality flags than your current defaults |
| Amber warning in View Command | Current UI selections differ from the saved settings file |

### Run window folder colors

| Color | Meaning |
|---|---|
| Amber | The folder's files are moving to `Completed\` |
| Green | They have moved |
| Red | They weren't moved |

For full context, see the relevant workflow pages: [Remux Workflow](03-Remux-Workflow), [Transcode Workflow](04-Transcode-Workflow), and [HDR and Special Cases](07-HDR-and-Special-Cases).

## 10.6 Hidden Folders the App Maintains

Subfolders the app creates and excludes from the file tree:

| Folder | Location | Purpose |
|---|---|---|
| `Remux\` | Inside input directory | Saved Remux settings files |
| `Transcode\` | Inside input directory | Saved Transcode settings files |
| `Completed\` | Inside input directory | Source files moved here after successful processing |
| `Logs\` | Inside output directory | Per-run log files (one session folder per run) |
| `Processing\` | Inside output directory | The file being written right now |
| `Ripping\` | Inside Rip's output directory | A disc's ripped titles, until the whole disc is done |
| `ISO\`, `Rip\`, `Completed\`, `Logs\` | Inside the Backup Directory | Rip's backups, disc records, finished backups and logs |

For full context, see [Auto-Move](09-Auto-Move) and [Logging Preferences](06e-Preferences-Logging).

## 10.7 File Extension and Category Suffixes

Brief list of the extras filename suffixes the app recognizes:

- `-trailer`
- `-featurette`
- `-deleted`
- `-behindthescenes`
- `-interview`
- `-scene`
- `-short`
- `-other`

These follow Plex's standard suffix conventions. Files with these suffixes are organized into categories in the file tree and are exempt from year-tag warnings. For descriptions and full Plex naming conventions, see **[Appendix B: Plex Naming Cheat Sheet](Appendix-B-Plex-Naming)**.

## What's Next

You've reached the end of the main guide. From here:

- **[Appendix A: Glossary](Appendix-A-Glossary)** — Definitions for technical terms (NVENC, QSV, EAC3, PGS, etc.).
- **[Appendix B: Plex Naming Cheat Sheet](Appendix-B-Plex-Naming)** — Quick reference for the naming conventions the app expects.
- **[Appendix C: Recommended Source Quality](Appendix-C-Source-Quality)** — Guidance on when transcoding is worth the time vs. when to leave a file alone.
- **[Appendix D: Changelog](https://github.com/asheimo/Transcode-Tools/releases)** — On the GitHub Releases page.
