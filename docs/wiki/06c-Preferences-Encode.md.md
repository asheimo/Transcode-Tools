# Preferences: Encode

The Encode tab is where you configure how the app drives your GPU during transcode. It's the most consequential tab in Preferences — the values you set here become the defaults baked into every transcode command, including ones run with no per-file settings.

[Image: prefs-encode-tab.png]

The tab has a **GPU Vendor** dropdown at the top that swaps the panel below it. NVIDIA users see one set of options; Intel users see a different set. We'll cover both.

## GPU Vendor

The dropdown at the top of the Encode tab. Two choices:

- **NVIDIA** — uses NVENC for hardware-accelerated encoding. The CommandBuilder branches to the CUDA pipeline (`-hwaccel cuda -hwaccel_output_format cuda`, NVENC encoders, `yadif_cuda` for deinterlace, etc.).
- **Intel** — uses Quick Sync Video (QSV) for hardware-accelerated encoding. The CommandBuilder branches to the QSV pipeline (`-hwaccel qsv -hwaccel_output_format qsv`, QSV encoders, `vpp_qsv` for color conversion and deinterlace, etc.).

The vendor you pick should match the GPU you actually have. If you have both — say, an NVIDIA discrete card and an Intel iGPU on the same system — you can pick either. NVIDIA discrete cards are typically faster for encoding; Intel QSV is fine for casual use and may be the only option on laptops without discrete GPUs.

Switching vendor takes effect on the next folder load. Existing saved settings files don't change — they were saved with the vendor active when you saved them, and they'll run with that vendor's command structure regardless of the current setting. If you switch vendors and want your saved settings to use the new vendor, re-save them.

When to change this: when you switch hardware, or when you want to test what the other pipeline produces on your specific source material. Quality differences between NVENC and QSV are small but real, and which is better can depend on the source.

## NVIDIA Panel

When GPU Vendor is set to NVIDIA, the panel below shows NVIDIA-specific options.

[Image: prefs-encode-nvidia-panel.png]

### Default Preset

A dropdown of NVENC presets. The NVENC preset controls the speed/quality trade-off in the encoder — lower numbers are faster but lower quality, higher numbers are slower but higher quality.

Options:

- **None** — no preset specified; ffmpeg uses NVENC's internal default
- **p1** — fastest, lowest quality
- **p2**
- **p3**
- **p4**
- **p5** — the value the app's confirmed-optimal settings are tuned around
- **p6**
- **p7** — slowest, highest quality

In practice, the difference between p5, p6, and p7 in output quality is small and getting smaller as NVENC silicon evolves. The difference between p1 and p5 is meaningful (visible artifacts at p1 on complex scenes). The recommended value in the reference doc is p5, which is what's set in the app's pixel-tested optimal settings.

When to change this: if you have a long encode queue and want to favor speed, drop to p4 or p3. If you're encoding a small number of high-importance files (a 4K master, say) and have hours to spare, try p7 and compare.

### NVENC Quality Flags

A free-form text field that becomes the rest of the encoder arguments. The app's confirmed-optimal value (from extensive pixel-level testing on real source material):

```
-preset p5 -cq 19 -spatial-aq 1 -aq-strength 10
```

What each flag does:

- **-preset p5** — the preset above (also configurable via the dropdown; if both are set, the dropdown wins). Listed here for completeness.
- **-cq 19** — Constant Quality mode at level 19. Lower numbers are higher quality and larger files; higher numbers are lower quality and smaller files. CQ 16, 17, and 19 are pixel-indistinguishable from each other in testing, so 19 is the sweet spot — same quality, smaller files.
- **-spatial-aq 1** — Enable spatial adaptive quantization. The encoder allocates more bits to detail-rich areas of each frame and fewer bits to flat regions, improving perceived quality at the same bitrate.
- **-aq-strength 10** — How aggressively spatial AQ shifts bits around. The reference doc specifically calls 10 a sweet spot for detail retention.

You can experiment with other flags here. Common things to add:

- **-rc-lookahead N** — how many frames the encoder considers ahead when making rate decisions. Higher = better quality at slight CPU cost.
- **-b_ref_mode middle** — improves quality on B-frame use, generally a small win.
- **-multipass fullres** — two-pass encoding for higher quality at the same bitrate (slower).

You can also remove flags if you want simpler output. Setting this field empty falls back to ffmpeg/NVENC defaults.

### A note on hardware ceilings

The reference doc notes that on an RTX 3060, there's roughly a **36% sharpness loss vs source** at any flag combination — that's the NVENC silicon's hardware ceiling, not a tuning problem. No flag combination significantly improves it further at acceptable FPS. Newer cards (RTX 4000-series and up) close this gap; older cards (GTX 10-series) have higher ceilings. Adjust expectations to match your hardware.

If you absolutely need the highest possible quality, software encoding with x265 on the CPU produces visibly better results — but it's not currently supported by Transcode Tools. (It's on the [active backlog](https://github.com/asheimo/Transcode-Tools/issues).)

## Intel Panel

When GPU Vendor is set to Intel, the panel below shows Intel-specific options.

[Image: prefs-encode-intel-panel.png]

### Default Preset

A dropdown for the QSV preset, similar in spirit to NVENC's. Available values follow ffmpeg's QSV preset list.

When to change this: same logic as NVIDIA — favor speed for bulk work, favor quality for small batches of important files. Note that **QSV requires** a preset to be set when `-global_quality` is in use (which it always is by default), so leaving this on None can produce a warning or unexpected behavior.

### QSV Quality Flags

A free-form text field, similar to NVIDIA's. The app's default value:

```
-global_quality 23 -scenario 3 -mbbrc 1 -rdo 1 -adaptive_i 1 -adaptive_b 1
```

What each flag does:

- **-global_quality 23** — QSV's equivalent of NVENC's CQ. Activates ICQ (Intelligent Constant Quality) mode at level 23. Lower numbers are higher quality, larger files. 23 is the value the app's defaults are tuned around.
- **-scenario 3** — selects the encoder scenario preset (loosely "remote display"). Adjusts how the encoder makes trade-offs based on assumed content type.
- **-mbbrc 1** — macroblock-level bit rate control. Improves bit allocation within each frame.
- **-rdo 1** — rate-distortion optimization. Lets the encoder evaluate quality vs file size more carefully when picking encoding decisions.
- **-adaptive_i 1** — adaptive I-frame placement. Lets the encoder decide where to insert keyframes based on scene content rather than at fixed intervals.
- **-adaptive_b 1** — adaptive B-frame placement. Same idea for B-frames.

All of these flags are valid for both `hevc_qsv` and `h264_qsv`.

There are also some QSV-specific gotchas to know about if you're tuning aggressively:

- **-look_ahead N** — h264_qsv only. Adds lookahead in the encoder.
- **-look_ahead_depth N** — for hevc_qsv, requires `-extbrc 1` to be active.
- **-global_quality** activates ICQ mode and **requires** a preset to be set (in the Default Preset dropdown above).

### About the QSV color-range fix

The app uses `vpp_qsv` (the oneVPL Video Processing Pipeline filter) for 8-bit→10-bit conversion and deinterlace, **not** `scale_qsv`. This is intentional and important.

`scale_qsv` has no range control, which means it expands limited-range (16–235) pixel values to full range during a `yuv420p` → `p010le` conversion. The result is washed-out blacks and crushed shadow detail — sometimes subtle, sometimes very noticeable depending on the source.

`vpp_qsv` has documented `out_range=tv` support, which preserves limited-range values correctly. The exact filter the app uses:

```
-filter:v vpp_qsv=format=p010le:out_range=tv:scale_mode=hq
```

`scale_mode=hq` matters too — the default `auto` mode resolves to `low_power` on most hardware, which produces visibly softer output. `hq` forces high-quality scaling.

This is all built into the CommandBuilder; you don't configure it directly in Preferences. But knowing it's there explains why QSV output looks correct on this app when other QSV-based tools have washed-out blacks.

## What's Next

- **[Tool Paths](06a-Preferences-Tool-Paths.md)** — Where the tools live.
- **[Logging Preferences](06e-Preferences-Logging.md)** — Verbose ffmpeg logging is the next thing to tune if you're debugging encode issues.
- **[HDR, Dolby Vision, and Special Cases](07-HDR-and-Special-Cases.md)** — Color-coded indicators in the video panel and how the app handles each case.
