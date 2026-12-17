# Transcode Tools

GUI to rip, remux and transcode videos based on the teachings and mentoring of [Lisa Melton](https://lisamelton.net) and the Hive Mind of Video Transcoding.

## About

I hate having to do things in multiple tools and/or from the command line. That's just how I grew up, GUI all the way. So after spending some time transcoding my own videos using both Lisa's [transcode-video](https://github.com/lisamelton/video_transcoding) and [other-transcode](https://github.com/lisamelton/other_video_transcoding), and other tools such as [FFmpeg](http://ffmpeg.org/), MKVToolnix, etc. I decided I wanted to roll my workflow into a one-stop shop. 

I'm not re-inventing the wheel, just taking tools that perform functions very well and putting a graphical face on them, so that to me,
they are easier to use and batch friendly at the same time.

## What it does

Three modes, in the order you would use them. Each one works on its own too.

- **Rip** — backs up your DVDs and Blu-rays with MakeMKV and plays the disc's own menus, so you can see which title is which. Look the movie or show up on TMDB or TheTVDB, name the titles, and they are ripped into folders named the way Plex wants them.
- **Remux** — keeps only the audio and subtitle tracks you want, in the order you want. Nothing is re-encoded.
- **Transcode** — makes the files smaller, to HEVC or H.264, on your NVIDIA or Intel GPU.

You can set up as many files as you like, then run them in one go.

**The [User Guide](https://github.com/asheimo/Transcode-Tools/wiki) explains each mode step by step.** It is also in the app under Help → User Guide.

## Requirements

- 64-bit Windows 10 or 11
- For Transcode: an NVIDIA GPU with NVENC (RTX 30-series or newer recommended) **or** an Intel GPU with Quick Sync. The other modes don't need one.

The work is done by these tools, which you install yourself. You only need the ones for the modes you use:

| Tool | Rip | Remux | Transcode | Download |
|------|:---:|:-----:|:---------:|----------|
| **MakeMKV** | ✔ | | | [makemkv.com](https://www.makemkv.com/download/) |
| **MKVToolNix** (mkvmerge) | ✔ | ✔ | | [mkvtoolnix.download](https://mkvtoolnix.download/downloads.html#windows) |
| **FFmpeg** (ffprobe) | | ✔ | ✔ | [gyan.dev](https://www.gyan.dev/ffmpeg/builds/) |
| **FFmpeg** (ffmpeg) | | | ✔ | the same download |
| **Subtitle Edit** | | optional | | [nikse.dk](https://www.nikse.dk/subtitleedit) |
| **Java**, 64-bit | some Blu-ray menus | | | [adoptium.net](https://adoptium.net/temurin/releases) |

For FFmpeg, take the "release full" or "release essentials" build. Both support NVIDIA and Intel encoding. Use version 8.0 or newer: on NVIDIA, older ones leave out part of the HDR10 information.

MakeMKV does DVDs for free. Blu-rays need a registration key or its free evaluation.

VLC comes with the app, and so does .NET. Neither needs installing.

## Installation

The app is portable: there is no installer.

1. Download the `win-x64.zip` from the [latest release](https://github.com/asheimo/Transcode-Tools/releases/latest)
2. Extract everything to a folder you can write to (not Program Files), and keep the files together
3. Run `TranscodeTools.exe`

The first time you set a folder in a mode, the app looks for the tools that mode needs. If it can't find one, it tells you which and takes you to Preferences → Tool Paths to set it.

Everything the app saves stays beside `TranscodeTools.exe`, including `settings.json`, which holds your TMDB and TheTVDB keys. Copy the folder and your settings go with it, so take `settings.json` out before you give a copy to someone else.

### Upgrading from 1.1 or earlier

Settings used to be kept elsewhere and are not carried over, so set your preferences again. Then you can delete what the older version left behind:

- `%AppData%\TranscodeTools\`
- `%LocalAppData%\TranscodeTools\`
- `%LocalAppData%\Transcode_Tools\`

## TMDB and TheTVDB

Rip mode's Find needs your own key for at least one of them:

- **TMDB**: an API Read Access Token, from your account's API settings on [themoviedb.org](https://www.themoviedb.org)
- **TheTVDB**: an API key, from your account's API Keys page on [thetvdb.com](https://thetvdb.com)

Add them in Preferences → Rip → Lookup sources.

What Find reads is saved with each disc, and the app shows the date it was read. TMDB doesn't allow its data to be kept longer than 6 months, so run Find again or delete the disc's record within 6 months of that date.

This program uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB. Metadata provided by [TheTVDB](https://thetvdb.com).

## License

The code is under the [MIT license](LICENSE). A release also contains VLC (LGPL) and a DVD plugin (GPL), so the download as a whole is under the GPL, version 2 or later. The `licenses` folder in the download has the details, and the plugin's source is attached to each release.

## Problems and ideas

Please open an [issue](https://github.com/asheimo/Transcode-Tools/issues).
