# Transcode Tools Open Items

The one list of what is open: bugs, ideas and tests still to run. An item keeps its number. When it is done it moves to Closed, with the date and its test. What was built and why is in `TranscodeTools_Reference.md`; tests are in `Test_Plan.md`.

Started 2026-12-29 from the reference doc's Active Backlog, the player plan and the 2026-12-23 handoff.

## The list

**Rip**

- 9: One shared VLC player class
- 10: Pick rules refactor, then its wiki page

**Remux and Transcode**

- 11: Run window messages review
- 14: Default and Forced checkboxes
- 15: CPU encoding (x264, x265)
- 16: Resolution dropdown
- 17: HDR10+ passthrough
- 18: Intel fallback decoder
- 19: Frame captures for comparing source and transcode
- 28: Files saved for the other GPU (tabled for a later version)

**Whole app**

- 21: Spell checker for typed names
- 22: Manage Files (tabled for now)
- 23: Logging: what gets logged and when
- 24: Message boxes in the app's look
- 25: Real tabs for the three modes
- 26: Remux and Transcode window resizing
- 27: Dark mode, DataGrid and code cleanup

## Rip

### 9. One shared VLC player class

`DiscPlayer` and `PlayWindow` each make their own `LibVLC` and `MediaPlayer`, stop VLC on a worker thread, release in the same order (stop, let go of the view, catch off, player, LibVLC) and wire `VideoWindow.CatchStray`. One class owning those, with each player passing its own options, so a fix to one can't be missed in the other. Its test: both players load, play and close as before.

### 10. Pick rules refactor, then its wiki page

The Blu-ray pick code has grown rule by rule (start-up asking, skips before/after Enter and after a pick, loops, held pick, clip matches, held-pick limits, program failure). Put the one question - what is the disc playing: menu, intro, content, extra - in one place. First a written list of every current rule, the disc and log it came from and its tests; then a replay check that feeds the saved bd_debug.log/player.log files through the new code and compares its picks with the recorded ones

The wiki page, after the refactor (Andy, 2026-12-22): A Reference page (`11-How-the-Rip-Player-Works.md`, linked from Home and 02a) covering how picks are found on DVD and Blu-ray, skips, the return to the menu, the video window handling, known limits and how to help (which logs, GitHub issues, open questions). Decided: no M and S keys (not ready to expose them), no disc names (keeps clear of copyright; describe the cases generally).

## Remux and Transcode

### 11. Run window messages review

Queued 2026-11-29 (Andy: list every circumstance first, then model the wording). The move-result lines ("Move skipped…"), the "Files Already in Completed" box buttons (Yes/No read as stop after the overwrite box), a Test Mode "Seeking to 10:00…" line, and "--- Complete ---" printed after a failed file.

### 14. Default and Forced checkboxes

They are read-only now; make them changeable (IsDefault, IsForced).

### 15. CPU encoding (x264, x265)

Rough implementation next, followed by design discussion on how to handle encode method selection (NVENC vs QSV vs CPU) in the UI.

### 16. Resolution dropdown

Waits for scaling in ffmpeg.

### 17. HDR10+ passthrough

Waiting on ffmpeg (Andy, 2026-12-29). Its NVIDIA encoder doesn't write HDR10+ (checked in its source, 2026-12-29), so a transcode comes out as HDR10. The app marks these files with a blue Track Info cell (#3498DB).

### 18. Intel fallback decoder

Part of a larger discussion (Andy, 2026-12-29): which encoders are available and which the app allows, since each could need its own settings. See also 15 and 28.

The case that raised it: on Intel, a source format with no Intel decoder listed (anything but H.264, HEVC, MPEG-2, VC-1, VP8, VP9 and AV1) is given the H.264 decoder, which is the wrong one. DVD, Blu-ray and UHD formats are all listed. NVIDIA names the decoder after the codec, so it isn't affected.

### 19. Frame captures for comparing source and transcode

Time definition input for frame captures at same timestamp for source vs transcode.

### 28. Files saved for the other GPU

Tabled for a later version (Andy, 2026-12-29); it stays as it is until then. GPU Vendor decides for the whole app, and a file saved for the other vendor is red and won't run until it is saved again. The questions for later: whether a file may run on the GPU it was saved for, so one run could use both; whether the app checks which GPUs the PC has; and whether all the red files could be updated at once instead of one by one.

## Whole app

### 21. Spell checker for typed names

Windows' own, which WPF text boxes can turn on: a squiggle and suggestions on right-click, in Rip's Name column and disc name box and Remux's Rename box. It only points words out, since real names will be flagged too.

### 22. Manage Files

Tabled for now (Andy, 2026-12-30): it takes more thought. One window to clean up what each stage has finished with: ISOs, Rips, Remuxes, Transcodes, Transferred, a tab each, with a list to tick. It was the Completed Items window (2026-11-26). A first version was written that day and not tested: list, Restore and Delete.

Agreed so far (Andy, 2026-12-30):

- Tabs, with a checkbox list, opened from the File menu in any mode. Off the menu while it is tabled; `ManageFiles_Click` in MainWindow is still there for it
- Every tab starts with no folder; it is chosen with Browse each time, since files are deleted here. No dropdown of recent folders
- Only finished items are the point; the first version lists unfinished ones too
- Nothing depends on an earlier stage, which a user may have cleaned up

To think through:

- Rip: a finished disc can still be in `ISO\` when the move to `Completed\` is turned off. Its record says it is complete
- Rip's logs: kept or deleted with the disc. 67 MB for 65 discs. Item 10 replays the saved player and bd_debug logs. Logs with no backup left are orphans; one idea is to keep a disc on the list while its logs are there
- Remux and Transcode keep no record of what is finished, so with the move off the app can't tell
- Transferred: whether the app copies to Plex and checks the copy, or Andy copies and the app checks
- Remuxes for Originals: main titles to Originals on minifileserver, extras cleaned out. The share Reliant sees it by is read-only

### 23. Logging: what gets logged and when

Its own topic since 2026-12-07 (Andy), not started. What each level holds, whether the level on screen is separate from the log files, where it is chosen, and error highlighting and search in Rip's output window. The facts and the highlight requirements are in `Player_Integration_Plan.md`, "Logging: what gets logged, when and how".

### 24. Message boxes in the app's look

Rip's are done. 47 calls in Remux, Transcode, the Run window and start-up still use the Windows box.

### 25. Real tabs for the three modes

Andy, 2026-11-26. Tabs instead of buttons that hide each view. A tab control unloads the pages not shown, the player with them, so test how the player comes back.

### 26. Remux and Transcode window resizing

How the two views' layouts behave when the window is resized, and whether they should remember their size the way Rip mode does (they currently always open at 1000 × 820).

### 27. Dark mode, DataGrid and code cleanup

Step 12: dark mode and Fluent polish, DataGrid in place of ListView and GridView, code refactor.

## Tests still marked pending

| Test | What it checks | Where it stands |
| --- | --- | --- |
| BL-T6 | The run lists only the tracks it uses | Seen on the next transcode with a burned subtitle or an unchecked audio track |
| AZ-T3 | A pick with no single title | Waits for a disc with such a pick |
| AZ-T5 | A DVD title with an audio track it doesn't offer | Waits for a disc with such a title |
| AM-T4 | An ignored jump on a DVD goes to the menu | Passes when it is seen; can't be made to happen |
| AO-T5 | A picture left in VLC's own window is shown again | Passes when it is seen; can't be made to happen |
| AQ-T3 | A blocked menu call, and a second failure | Passes when it is seen; can't be made to happen |

## Closed

| # | Item | Closed |
| --- | --- | --- |
| 13 | Replace robocopy | 2026-12-30: the app copies a Remux file with nothing saved itself, with progress and Cancel (BQ-T1, BQ-T2) |
| 12 | View Command's quality flags | 2026-12-30: it shows the saved settings, what is on screen, or both with the differences highlighted (BO-T1 to BO-T3) |
| 6 | Start backups by themselves | 2026-12-30: a Preferences setting; a disc already in when the app opens or Rip is switched to waits for the button (BM-T1 to BM-T5, BM-T7, BM-T8) |
| 5 | Eject when a backup completes | 2026-12-30: a Preferences setting, and Eject on a drive's right-click menu except for a mounted ISO (BM-T1, BM-T2, BM-T6, BM-T9) |
| 20 | robocopy verbose logging | 2026-12-29: dropped, robocopy is being replaced (13) (Andy) |
| 8 | Run Info again on a disc | 2026-12-29: not doing it, too little gain (Andy). It only helps a disc already named when a reading fix comes along. Until then: move the disc's `disc.json` aside so Info runs again, and name the titles again |
| 7 | Back to the player without a click | 2026-12-29: Tab goes from the name to the type and back to the player, which does it (Andy) |
| 3 | Tearing in a transcode of A View to a Kill | 2026-12-29: played fine after the refresh rate change (Andy). It was the playback (G-SYNC), not the file |
| 2 | H.264 output from a 10-bit source | 2026-12-29: a Bit Depth dropdown for HEVC and H.264 (BL-T3 to BL-T5) |
| 1 | Intel presets | 2026-12-29: each GPU vendor's files get that vendor's own list (BL-T7) |
| 4 | Auto-move testing | 2026-12-29: the last case passed (BL-T1) |
