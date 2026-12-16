# Part 2: Concepts

The Quick Start got you through the workflow once. This page explains *why* the app is shaped the way it is — the folder model, what the settings files actually do, the difference between Remux and Transcode at a deeper level, and what hardware acceleration is doing for you. Read this once and the rest of the guide makes a lot more sense.

## 2.1 The Folder Model

Remux and Transcode are built around two folders: an **input directory** and an **output directory**. Almost every operation in the app is some variant of "read from input, do work, write to output." (Rip has a Backup Directory in place of the input; see [Back Up and Play a Disc](02a-Rip-Backup-and-Play).)

### What the input directory expects

The input directory is the folder *containing* your movie folders — not a movie folder itself.

```
D:\MyRips\                              ← this is your input directory
  Beetlejuice (1988)\
    Beetlejuice (1988).mkv
  The Lord of the Rings (2001)\
    The Lord of the Rings (2001).mkv
  Dune (2021)\
    Dune (2021).mkv
    Theatrical Trailer-trailer.mkv
    Deleted Scenes-deleted.mkv
    The Making Of-featurette.mkv
```

Each subfolder is a movie (or TV show — more on that below), and the app expects each to contain a properly-named main title file. Extras like featurettes, deleted scenes, and behind-the-scenes content live in the same folder as the main title and are recognized by their filename suffix (`-featurette`, `-deleted`, `-behindthescenes`, etc.).

### What the output directory does

The output directory is just where finished files land. The app creates a mirror of the input folder structure inside it as it processes files. An empty folder is the cleanest starting point, but you can point it at an existing library if you're adding new content alongside old.

### Movies vs TV shows

Movies live in flat folders (one folder per movie, files inside). TV shows have an extra layer:

```
D:\MyRips\
  Breaking Bad\
    Season 01\
      Breaking Bad - S01E01.mkv
      Breaking Bad - S01E02.mkv
    Season 02\
      Breaking Bad - S02E01.mkv
```

The app detects this automatically — any folder with subfolders in it is treated as a TV show, and its subfolders are listed as seasons. Movies don't need any of that; just `Title (Year)\Title (Year).mkv` and you're set.

### Plex naming, briefly

The app assumes you've named your files using Plex naming conventions (or close to them). This is what enables Plex, Jellyfin, Emby, and similar media servers to look up your files in online databases and pull down posters, descriptions, and metadata.

The short version: movies are `Title (Year)`, TV episodes are `Show - SXXEYY` (Rip adds the year and the episode's title), and resolution suffixes (`-1080p`, `-2160p`) help when you have multiple versions of the same title.

For the full reference, see Plex's official docs:
- [Plex: Movie naming](https://support.plex.tv/articles/naming-and-organizing-your-movie-media-files/)
- [Plex: TV show naming](https://support.plex.tv/articles/naming-and-organizing-your-tv-show-files/)

If your existing files don't match these conventions, the app's [File Name Corrections](05-File-Name-Corrections) features (Part 5) will help you get there.

## 2.2 Settings Files

Every time you save settings for a file in the app, a small settings file gets written to disk. Understanding these files makes a lot of confusing things click into place.

### What's actually in a settings file

A settings file holds the choices you made for one file: which tracks to keep, in what order, and how to convert them. It is plain text in JSON format.

The command itself is not saved. When you run the file, the app builds the `mkvmerge` or `ffmpeg` command from your choices, the folders selected at the time, and the tool paths in Preferences. So you can change the Output Directory, or move a tool, without saving your files again. **View Command** shows the command.

Older versions of the app saved finished commands in `.txt` files. Those are no longer used. If the app finds any when you choose an input folder, it offers to delete them.

### Where settings files live

Settings files are stored alongside your source files, in a subfolder of the input directory:

```
D:\MyRips\
  Remux\                                ← created when you save remux settings
    Beetlejuice (1988)\
      Beetlejuice (1988).json
  Transcode\                            ← created when you save transcode settings
    Beetlejuice (1988)\
      Beetlejuice (1988).json
  Beetlejuice (1988)\
    Beetlejuice (1988).mkv              ← your actual source file
```

Two important consequences of this:

- **Remux and Transcode have separate settings.** The same movie can have remux settings and transcode settings saved at the same time, in different folders.
- **Settings travel with the input folder.** If you move your input directory, the settings come along. If you reopen the same input directory next week, your saved settings reload automatically.

### Green titles vs untouched files

When a file has saved settings, its title in the right pane has a **green** background.

A **red** background means the saved settings can't be used until you save them again. Point at the file to see why: for example, they were saved for an NVIDIA GPU and you've since switched to Intel.

This matters for runs: when you click **Run Remux** or **Run Transcode**, files *with* settings get processed using them. Files *without* settings are copied as they are in Remux, and transcoded with the defaults in Transcode. (Turn off [Always Convert to HEVC](06c-Preferences-Encode) and Transcode copies them too.) You don't need to save settings for every file — you only save settings when you want to override the default behavior.

### Editing, deleting, regenerating

You don't usually need to touch the settings files directly. The normal workflow is:

- **To edit:** select the file in the app, change settings, click Save again and confirm the overwrite.
- **To delete:** right-click the file in the right pane and choose **Delete Settings File**. You'll be asked to confirm.
- **To find them on disk:** right-click the file and choose **Open Settings Folder**.

## 2.3 Remux vs Transcode

Both modes produce an MKV file as output. The difference is what they do to the video stream on the way through.

### Remux: copy without re-encoding

A remux opens the source MKV, picks the tracks you want, and writes a new MKV with just those tracks. The video data is *bit-for-bit identical* to what came in — no decoding, no re-encoding, no quality loss. Audio and subtitle streams are also typically copied as-is.

What you can change in a remux:

- Which audio tracks are included, and in what order
- Which subtitle tracks are included, and in what order
- Subtitle track titles (the human-readable name, like "English [SDH]")

What you *can't* change in a remux:

- The Default and Forced flags. Each track keeps the ones it came with
- The video itself — resolution, codec, bitrate, file size of the video stream
- Audio formats (you can pick which AAC track to keep, but you can't convert AC3 to AAC)

Remuxes are fast — a 2-hour movie remuxes in 30 seconds to a couple of minutes, mostly limited by disk speed. Use remux when:

- You have a Blu-ray rip with eight foreign-language tracks and twelve subtitle tracks and you want a clean version with just English audio + English subs
- You want to fix track ordering or default flags
- You need an archive master before transcoding

### Transcode: actually re-encode

A transcode decodes the source video and re-encodes it. This is where file size reductions happen — and also where (small) quality losses happen, because re-encoding is lossy by definition.

What you can change in a transcode:

- The video codec (HEVC or H.264) and quality settings
- Audio formats and bitrates per track (e.g., convert lossless TrueHD to EAC3 at 640 kbps)
- Whether to burn forced subtitles into the video

A transcode of a 1080p movie typically takes 5–15 minutes on a modern GPU. The output file is usually 30–60% the size of a typical Blu-ray rip when going from H.264 to HEVC, sometimes more.

### When to remux only, transcode only, or do both

- **Remux only:** when source quality matters more than disk space. Archive masters, films you want to keep at maximum fidelity.
- **Transcode only:** when you've already got a clean source and just want it smaller. Less common in this app's workflow because remux is so cheap.
- **Both (recommended):** remux to make a clean archive master, then transcode the remuxed file to make a smaller delivery copy. This is the workflow the app is built around.

## 2.4 A Worked Example

Let's walk through a single movie through the full pipeline so the abstractions above feel concrete.

You've ripped *Dune (2021)* from a 4K UHD Blu-ray. The raw rip is 78 GB and contains:

- 1 video track (HEVC 2160p, HDR10)
- 6 audio tracks (English Atmos, English commentary, French, German, Spanish, English descriptive audio)
- 14 subtitle tracks (English, English SDH, French, German, Spanish, plus forced variants of each)

That's a lot to keep around forever. Here's how the workflow shapes it:

### Stage 1 — Remux

Input: `D:\Rips\Dune (2021)\Dune (2021).mkv` (78 GB)

You open Transcode Tools, set the input directory to `D:\Rips`, set the output to `D:\Remuxed`, click on Dune, and pick what you want:

- Audio: English Atmos (track 0), English commentary (track 1)
- Subtitles: English (full), English forced

You save the settings (creates `D:\Rips\Remux\Dune (2021)\Dune (2021).json`), run the remux, and end up with:

`D:\Remuxed\Dune (2021)\Dune (2021).mkv` (~76 GB — barely smaller, because remux just dropped some unused audio/subtitle tracks; the video itself is unchanged)

This is your **archive master**. Lossless, just trimmed down to the tracks you actually care about. If you ever want to go back and produce a different transcode, this is the file you start from.

### Stage 2 — Transcode

Input: `D:\Remuxed\Dune (2021)\Dune (2021).mkv` (the file you just made)

You set Transcode Tools to Transcode mode, point input at `D:\Remuxed`, output at `D:\Library\Movies`, click Dune, and:

- Video: HEVC at the default NVENC settings (preset p5, cq 19, etc.)
- Audio: English Atmos → click **+** to add an EAC3 640 kbps copy, then uncheck the original; English commentary → keep as-is
- Subtitles: don't burn anything (the forced track is just optional captions for alien dialogue)

Save settings, run transcode, and end up with:

`D:\Library\Movies\Dune (2021)\Dune (2021).mkv` (~22 GB — about a 70% reduction from your archive master)

This is your **delivery copy** — what gets pointed at by Plex, served to your devices, watched. It's much smaller, plays anywhere, and looks nearly indistinguishable from the master at normal viewing distance.

You now have:

- The original raw rip on disk if you want it (or you delete it after the remux)
- An archive master at 76 GB, lossless except for the trimmed tracks
- A delivery copy at 22 GB

If you only have one disk of space, you delete the raw rip after the remux finishes and keep the archive master plus the delivery copy. If you're really tight on space, you can even delete the archive master after the transcode finishes — but then you can't re-transcode without going back to the source disc.

## 2.5 Hardware Acceleration

Re-encoding video is one of the most computationally expensive things a PC does. There are three places that work can happen:

- **CPU** — using a software encoder like x264 (for H.264) or x265 (for HEVC). Highest quality at a given file size, but slow. *Not currently supported by Transcode Tools.*
- **NVIDIA GPU** — using NVENC, the dedicated video encoder built into RTX (and most GTX) cards. Very fast.
- **Intel GPU** — using Quick Sync Video (QSV), the dedicated video encoder built into modern Intel CPUs and Arc GPUs. Also very fast.

NVENC and QSV are both *hardware* encoders. They're separate, fixed-function chips on your GPU/CPU silicon — they don't compete with the rest of your machine for resources. You can encode while gaming, while editing photos, while doing basically anything else, and it just works.

### The trade-offs

The main thing to understand is the **speed vs. quality vs. file size** triangle. You can usually pick two of the three:

| Option | Speed | Quality | File Size |
|--------|-------|---------|-----------|
| **CPU x265** (not supported here) | Slow (often slower than realtime) | Excellent | Smallest |
| **NVENC HEVC** | Very fast (5–10x realtime) | Very good | Small |
| **QSV HEVC** | Very fast | Very good | Small |

For most people, NVENC and QSV are the right call. The quality difference vs. CPU encoding exists but is small, and the speed difference is enormous (a 2-hour movie in 10 minutes vs. 90 minutes). Disk space savings are more than enough to justify having a media library at all.

The settings the app ships with (`-preset p5 -cq 19 -spatial-aq 1 -aq-strength 10` for NVENC; `-global_quality 23 -scenario 3` and friends for QSV) were chosen by comparing output with the source in detail. You can override them in [User Preferences](06-User-Preferences) if you want, but the defaults are a good place to stay.

### What hardware acceleration doesn't help with

A few things to keep in mind:

- **Audio encoding is CPU-only.** When you re-encode an audio track to EAC3, that work is done on the CPU. It's fast (audio is tiny compared to video) but it's not GPU-accelerated.
- **Subtitle burn-in needs the GPU pipeline working end-to-end.** The app uses `overlay_cuda` so subtitles are composited on the GPU. It is available on NVIDIA only.
- **HDR is a delicate path.** HDR10 metadata passes through cleanly. HDR10+ dynamic metadata is currently flagged but not preserved (a known limitation). Dolby Vision can't be re-encoded by NVENC at all — those files are detected and copied through without transcoding. See [Part 7](07-HDR-and-Special-Cases) for the details.

## 2.6 What's Next

You've got the mental model now. From here, the workflow pages dig into the specifics:

- **[Remux Workflow](03-Remux-Workflow)** — The full version of what you saw in Quick Start, plus everything you can fine-tune.
- **[Transcode Workflow](04-Transcode-Workflow)** — Same, for the transcode side. The audio decisions section is especially worth reading if you have lossless tracks in your sources.
- **[File Name Corrections](05-File-Name-Corrections)** — When the input naming is messy, this is how the app cleans it up.
