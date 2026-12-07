# Appendix C: Recommended Source Quality

A practical guide to deciding when to bother transcoding a source and when to leave it alone. Not every file in your library is worth re-encoding — some sources have already been compressed too aggressively for transcoding to help, and some can produce *worse* output than the original if you're not careful.

This appendix is opinion-driven. Reasonable people will draw different lines. Use it as a starting point, not gospel.

## The Core Principle

Transcoding is a **lossy operation**. Every time you re-encode, you lose some information. Hardware encoders (NVENC, QSV) are very good — but they aren't magic. The general rule is:

> **Transcode from the highest-quality source you have access to. Don't transcode an already-compressed file unless you have a specific reason.**

The corollary: if your source is already smaller than what transcoding would produce, don't transcode.

## Sources Worth Transcoding

These are sources where transcoding typically saves substantial space without meaningful quality loss:

### Blu-ray rips (1080p)

A typical 1080p Blu-ray rip is 25–40 GB and uses H.264 or VC-1 encoding. Transcoding to HEVC at the app's default settings produces 5–10 GB output with no perceptible quality loss on normal viewing equipment.

- **Source:** 25–40 GB H.264/VC-1 1080p
- **After transcode:** 5–10 GB HEVC 1080p
- **Worth it?** Almost always yes.

### 4K UHD Blu-ray rips (2160p)

4K UHD discs are large — 50–100+ GB depending on length and bonus content. They use HEVC natively, so you're going HEVC → HEVC, but the source bitrate is much higher than necessary for typical viewing distances.

- **Source:** 50–100+ GB HEVC HDR 2160p
- **After transcode:** 15–30 GB HEVC HDR 2160p
- **Worth it?** Usually yes — but check for Dolby Vision first ([the app stream-copies DoVi sources](07-HDR-and-Special-Cases.md), so you won't get the savings in those cases).

### Lossless audio tracks on Blu-ray

If your source has TrueHD Atmos or DTS-HD MA, the audio alone can account for 4–10 GB on a typical movie. Re-encoding to EAC3 at 640 kbps produces audio that's perceptually indistinguishable from the lossless source on virtually all consumer equipment, at roughly 5% of the original size.

- **Source:** TrueHD Atmos at 4–10 GB
- **After re-encode to EAC3 640:** ~300–500 MB
- **Worth it?** Almost always yes. The lossless source is overkill for anything but specialized listening setups.

### DVD rips

DVDs are 480p MPEG-2 — old, and not very efficient by modern standards. Transcoding to HEVC produces meaningful savings.

- **Source:** 4–8 GB MPEG-2 480i/p
- **After transcode:** 1–3 GB HEVC 480p
- **Worth it?** Usually yes, especially given how easy it is to accumulate hundreds of DVD-source files.

## Sources Where You Should Pause

These are sources where transcoding may not help, or may even produce worse-looking results:

### Streaming service rips

Most streaming content (Netflix, Amazon, Disney+, etc.) is already heavily compressed at the source. A 1080p Netflix rip is often 4–6 GB — already in the size range you'd target with a transcode.

- **Source:** 4–6 GB H.264/HEVC 1080p (already aggressive bitrate)
- **After transcode:** 3–5 GB HEVC 1080p
- **Worth it?** Marginal. You save a little space, but you're encoding from already-degraded material. Lost detail in shadows and motion is more noticeable.

The right call here often depends on volume. If you have 500 episodes of a streaming-source TV show eating disk, the marginal savings add up. If you have one or two films, the work-to-savings ratio isn't great.

### Web rips of unknown provenance

Sources from torrent or download sites where the encoder is unknown should be approached carefully. A "1080p HEVC" file from such a source might be:

- A clean BD-encoded HEVC at moderate bitrate (great)
- A re-encode of a streaming rip (mediocre)
- A re-encode of a re-encode of a screener (poor)

There's often no way to tell from filename alone. A practical test: if the file plays cleanly with no obvious banding, blocking, or shadow detail loss, it's probably fine. If it already looks compressed, transcoding will make it look worse, not better.

### YouTube downloads, screen recordings, low-bitrate webrips

These are essentially terminal — they've been compressed enough that any further compression is destructive.

- **Source:** Already heavily compressed
- **After transcode:** Visibly worse than the source
- **Worth it?** No. Re-container if needed (remux into MKV) but don't re-encode.

## Sources to Leave Alone Entirely

### HDR10+ sources where preservation matters

The app currently doesn't preserve HDR10+ dynamic metadata across transcode. If HDR10+ is important to you, either:

1. **Remux only** — preserves HDR10+ since the video isn't re-encoded
2. **Wait** — HDR10+ passthrough is on the [active backlog](https://github.com/asheimo/Transcode-Tools/issues)

The app's transcode of an HDR10+ source preserves the underlying HDR10 layer, which most viewers won't notice as a loss. But if you want the dynamic metadata, transcode isn't your friend right now.

### Already-perfect encodes

If a source is already at your target codec and quality (e.g., a clean HEVC encode at a sane bitrate), there's nothing to gain from transcoding. You'd just lose information.

### Files where source quality is the point

Master-quality archival copies, reference encodes, sources used for further work — leave these alone. Transcoding produces a lossy copy; if you need lossless, remux only.

## Decision Tree

A simplified flow for deciding what to do with a given file:

1. **Is it a master/archival copy I shouldn't degrade?** → Don't transcode. Remux only or leave alone.
2. **Is the source already in your target codec at a moderate bitrate?** → Skip. Nothing to gain.
3. **Is the source already heavily compressed (streaming rip, unknown webrip)?** → Pause. Marginal value, risk of visible degradation.
4. **Is it Dolby Vision and DoVi preservation matters?** → Transcode is fine; the app will copy the video automatically. You'll get the audio/subtitle savings without video size reduction.
5. **Is it HDR10+ and preservation matters?** → Remux only.
6. **Is it a Blu-ray rip (1080p), 4K UHD, or DVD?** → Transcode. Substantial savings, minimal quality loss.
7. **Anything else?** → Probably transcode. Use [Test Mode](04-Transcode-Workflow.md) on a representative scene if you want to verify quality first.

## A Note on Test Mode

When in doubt, [Test Mode](04-Transcode-Workflow.md) is your friend. It encodes a 5-minute slice from the 10-minute mark of the source — fast enough to evaluate quickly, long enough to catch most quality issues.

A good test workflow:

1. Pick a complex scene (lots of motion, dark areas, fine detail) — usually around the 10-minute mark of an action movie or a high-detail establishing shot
2. Run Test Mode on it
3. Open both the test output and the source side-by-side in mpv or VLC
4. Compare on the actual playback equipment you'll use (your living room TV, not your laptop)

If the test output is acceptable, run the full encode. If not, raise quality (`-cq 17` instead of `19`) and try again.

## What's Next

- **[Appendix A: Glossary](Appendix-A-Glossary.md)**
- **[Appendix B: Plex Naming Cheat Sheet](Appendix-B-Plex-Naming.md)**
- **[Transcode Workflow](04-Transcode-Workflow.md)** — Including Test Mode, audio decisions, and the worked scenarios.
- **[HDR and Special Cases](07-HDR-and-Special-Cases.md)** — For DoVi/HDR10+ specifics.
