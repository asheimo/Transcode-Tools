# Appendix A: Glossary

Definitions for the technical terms and acronyms that come up throughout the guide. Roughly grouped by topic, with cross-links to the pages where each term is used in context.

## Video Codecs and Encoders

**H.264** — Also called AVC (Advanced Video Coding). The video codec that powered most digital video from roughly 2005–2015. Still widely supported. Larger files than HEVC at equivalent quality.

**HEVC** — Also called H.265 (High Efficiency Video Coding). The successor to H.264. Roughly 30–50% smaller files at equivalent quality. The default output format in Transcode Tools.

**NVENC** — NVIDIA's hardware video encoder, built into RTX (and most GTX) GPUs as dedicated silicon. Encodes H.264 and HEVC at high speed without using your main CPU. See [Encode Preferences](06c-Preferences-Encode).

**QSV** — Quick Sync Video, Intel's hardware video encoder. Built into modern Intel CPUs and Arc GPUs as dedicated silicon. The Intel equivalent of NVENC. See [Encode Preferences](06c-Preferences-Encode).

**x264** — A high-quality software encoder for H.264. Encodes on the CPU rather than the GPU. Slower than NVENC/QSV but produces smaller files at equivalent quality. *Not currently supported by Transcode Tools.*

**x265** — A high-quality software encoder for HEVC. The CPU-based equivalent of NVENC's HEVC encoder. *Not currently supported by Transcode Tools.*

## Audio Codecs

**AAC** — Advanced Audio Coding. A lossy audio codec used widely in streaming and Apple ecosystems. Generally good quality at moderate bitrates.

**AC3** — Also called Dolby Digital. A lossy 5.1-channel codec that's been around since the 1990s. Universal compatibility on home theater equipment.

**EAC3** — Also called Dolby Digital Plus or DD+. A more efficient successor to AC3 supporting higher bitrates and more channels. The recommended target for re-encoding lossless surround sources.

**FLAC** — Free Lossless Audio Codec. A losslessly-compressed audio format. Common in music libraries; rare in movies.

**TrueHD** — Dolby's lossless audio codec for Blu-ray. Often shipped with Atmos metadata for object-based surround. Common on premium Blu-ray releases.

**Atmos** — Dolby Atmos. An object-based surround format that adds height channels and per-object positioning data on top of an existing audio codec (usually TrueHD or EAC3). The metadata describes where sounds *should* come from rather than which channel to play them on.

**DTS-HD MA** — DTS High-Definition Master Audio. DTS's lossless audio codec for Blu-ray. Direct competitor to TrueHD.

**PCM** — Pulse Code Modulation. Raw uncompressed audio. The most lossless format possible because there's no compression at all. Large file sizes.

**Lossy vs. lossless** — A lossy codec discards some audio information to achieve smaller file sizes (you can't perfectly reconstruct the original). A lossless codec compresses without discarding anything (you can perfectly reconstruct the original). The app's audio decision model is built around never re-encoding lossy to lossy. See [Transcode Workflow → 4.5](04-Transcode-Workflow).

## Subtitle Formats

**PGS** — Presentation Graphics Stream. The standard subtitle format on Blu-ray. Image-based — each subtitle is a small bitmap rendered onto the video.

**VOBSUB** — The standard subtitle format on DVD. Also image-based, similar in concept to PGS but with lower resolution.

**SRT** — SubRip Text. A simple text-based subtitle format used widely for distribution. Plain text with timestamps.

**ASS / SSA** — Advanced SubStation Alpha (and SubStation Alpha). Text-based subtitle formats supporting styling, positioning, and effects. Common in fan subs and anime.

**Forced subtitle** — A subtitle track that contains only forced narrative captions — translations of foreign-language passages, on-screen text, alien dialogue, etc. — meant to be displayed automatically regardless of viewer subtitle preferences. See [Remux Workflow → 3.5](03-Remux-Workflow).

**Burn-in** — Rendering subtitle text directly into the video pixels. Once burned, the subtitle is part of the picture and can't be turned off. See [Transcode Workflow → 4.7](04-Transcode-Workflow).

## HDR and Color

**HDR** — High Dynamic Range. A general term for video with wider brightness and color range than standard SDR (Standard Dynamic Range). Multiple specific HDR formats exist.

**HDR10** — The baseline open HDR standard. Uses *static metadata* (one set of brightness hints for the entire film). Universally supported on HDR displays.

**HDR10+** — An evolution of HDR10 that adds *dynamic metadata* (per-scene or per-frame brightness hints). Better visual quality on capable displays. Currently flagged but not preserved by Transcode Tools.

**Dolby Vision (DoVi)** — A proprietary HDR format with dynamic metadata embedded as an *RPU layer* inside the video bitstream. Cannot be re-encoded with NVENC; the app stream-copies DoVi sources. See [HDR and Special Cases](07-HDR-and-Special-Cases).

**RPU** — Reference Picture Unit. The metadata layer Dolby Vision uses to carry dynamic HDR information inside the video stream itself.

**SEI** — Supplemental Enhancement Information. Metadata messages embedded in video streams. HDR10+ uses SEI messages to carry dynamic metadata.

**SDR** — Standard Dynamic Range. Conventional video without HDR. Most pre-2017 content is SDR.

**MaxCLL / MaxFALL** — Maximum Content Light Level / Maximum Frame Average Light Level. Static metadata values that tell HDR displays the brightest pixel and brightest average frame in the content. Pass through automatically as part of the HDR10 codec stream.

**bt.2020** — A wide color gamut standard used by HDR content. The color space the encoder targets when handling HDR sources.

**bt.709** — The standard color gamut for HD SDR content.

## Container and Stream Concepts

**Container** — The file format that wraps multiple streams (video, audio, subtitles) into a single file. MKV, MP4, AVI are all containers. The codec is what's *inside* the container.

**MKV** — Matroska Video. The container format Transcode Tools works with exclusively. Flexible, supports unlimited tracks, and handles modern HDR and audio formats well.

**Stream** — One track inside a container. A typical movie file has one video stream, one or more audio streams, and zero or more subtitle streams.

**Stream copy** — Copying a stream from input to output without decoding or re-encoding. Lossless, fast, and bit-for-bit identical. The basis of remuxing.

**Mux / Remux** — "Mux" is short for "multiplex" — combining multiple streams into a container. "Remux" is doing this with streams that already exist (no decoding). The Remux side of Transcode Tools.

**Transcode** — Decoding a stream and re-encoding it, usually to a different codec or quality. Lossy by definition. The Transcode side of Transcode Tools.

**Bitstream** — The encoded data of a video or audio stream. Manipulating a bitstream without decoding it is what stream copy and bitstream filters do.

## Hardware Acceleration

**Hardware acceleration** — Using dedicated silicon (GPU encoder, dedicated chips) to perform encoding/decoding instead of the general-purpose CPU. Much faster, with a small quality cost vs. high-quality software encoders.

**CUDA** — NVIDIA's parallel computing platform. The pipeline used to move video data through NVENC encoders and CUDA-based filters like `yadif_cuda` and `overlay_cuda`.

**Quick Sync** — Intel's marketing name for QSV. Same thing.

**Hardware decoder** — The chip that decodes incoming video. Separate from the encoder. NVDEC on NVIDIA, QSV on Intel.

**NVDEC** — NVIDIA's hardware video decoder. Used to decode source video for the transcode pipeline.

## Filters and Pipeline Concepts

**Filter chain** — A sequence of operations ffmpeg performs on video or audio between decoding and re-encoding. Examples: scale, deinterlace, color conversion, subtitle overlay.

**yadif** — "Yet another deinterlacing filter." A common ffmpeg deinterlace filter. The CUDA version (`yadif_cuda`) is what Transcode Tools uses for NVIDIA pipelines on interlaced sources.

**vpp_qsv** — Intel's video processing pipeline filter for QSV. Handles color/format conversion, deinterlace (`deinterlace=2`), scaling, and range preservation in one step.

**overlay_cuda** — A CUDA-based ffmpeg filter that composites one stream onto another. Used by the burn-in pipeline to render subtitles onto video frames on the GPU.

**libass** — A subtitle rendering library. Players use it to draw text-based subtitles (SRT, ASS).

**Color range** — Limited range (16–235 in 8-bit) vs. full range (0–255). Most video content is limited range; getting this wrong produces washed-out blacks or crushed whites. The QSV pipeline uses `vpp_qsv` specifically to preserve range correctly.

**10-bit / 8-bit** — The number of bits per pixel channel. 8-bit handles 256 brightness levels per channel; 10-bit handles 1024. HDR requires 10-bit; SDR works fine with 8-bit. The app's HEVC output is 10-bit unless you [choose 8-bit](04-Transcode-Workflow#bit-depth).

**4:2:0 / yuv420p** — A color subsampling format. Chroma (color) is stored at half the resolution of luma (brightness). Standard for video; halves storage with minimal perceptual loss.

**p010le** — A 10-bit packed YUV format used internally by hardware pipelines for HDR content. The `le` is "little-endian" byte order.

## Workflow Concepts

**Backup** — A complete copy of a disc on your hard drive, made by Rip. See [Back Up and Play a Disc](02a-Rip-Backup-and-Play).

**Title** — One video on a disc: the movie, an episode, or an extra. A disc usually has many.

**Settings file** — A file saved by Transcode Tools that holds the choices you made for one video. The app builds the mkvmerge or ffmpeg command from it when you run the file. Lives in the `Remux\` or `Transcode\` subfolder of your input directory. See [Concepts → 2.2](02-Concepts).

**Source / source file** — The input file being processed. Conceptually distinct from the output file the app produces.

**Master / archive master** — A clean, lossless version of a file (typically the output of a remux) kept for archive purposes. Used as the source for transcodes when you want a smaller delivery copy.

**Delivery copy** — A smaller, transcoded version of a file produced for streaming or playback on devices. The output of the Transcode side.

**Plex naming** — File and folder naming conventions that media servers like Plex use to match files to their metadata databases. See [Appendix B](Appendix-B-Plex-Naming).

## What's Next

- **[Appendix B: Plex Naming Cheat Sheet](Appendix-B-Plex-Naming)**
- **[Appendix C: Recommended Source Quality](Appendix-C-Source-Quality)**
- **[Appendix D: Changelog](https://github.com/asheimo/Transcode-Tools/releases)** — On the GitHub Releases page.
