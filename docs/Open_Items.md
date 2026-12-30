# Transcode Tools Open Items

The one list of what is open: bugs, ideas and tests still to run. An item keeps its number. When it is done it moves to Closed, with the date and its test. What was built and why is in `TranscodeTools_Reference.md`; tests are in `Test_Plan.md`.

Started 2026-12-29 from the reference doc's Active Backlog, the player plan and the 2026-12-23 handoff.

## The list

**Rip**

- 5: Eject when a backup completes
- 6: Start backups by themselves
- 7: Back to the player without a click
- 8: Run Info again on a disc
- 9: One shared VLC player class
- 10: Pick rules refactor, then its wiki page

**Remux and Transcode**

- 11: Run window messages review
- 12: View Command's quality flags
- 13: Replace robocopy
- 14: Default and Forced checkboxes
- 15: CPU encoding (x264, x265)
- 16: Resolution dropdown
- 17: HDR10+ passthrough
- 18: Intel fallback decoder
- 19: Frame captures for comparing source and transcode
- 20: robocopy verbose logging
- 28: Files saved for the other GPU (tabled for a later version)

**Whole app**

- 21: Spell checker for typed names
- 22: Completed Items window
- 23: Logging: what gets logged and when
- 24: Message boxes in the app's look
- 25: Real tabs for the three modes
- 26: Remux and Transcode window resizing
- 27: Dark mode, DataGrid and code cleanup

## Rip

### 5. Eject when a backup completes

Andy, 2026-12-20. A Preferences option. Only after a successful backup: a failed one stays in the drive so the error is seen.

### 6. Start backups by themselves

Andy, 2026-12-24. With it on, a disc put in is backed up without clicking Backup; the boxes still appear. Undecided: a switch in the window, or a setting in Preferences with a notice in the window.

### 7. Back to the player without a click

Andy, 2026-12-19. After naming a title, get the keys back to the player. Since then Tab goes Player, Name, Type, Player (2026-12-27), which may cover it. To settle: is a key that works from anywhere still wanted.

### 8. Run Info again on a disc

From the 2026-12-23 session. Info runs only after a backup, or at start-up for a disc with no record, and a fresh run drops the match and the names. The idea: an action on the disc's row that keeps the match and the names of titles that are still there. Not designed.

### 9. One shared VLC player class

`DiscPlayer` and `PlayWindow` each make their own `LibVLC` and `MediaPlayer`, stop VLC on a worker thread, release in the same order (stop, let go of the view, catch off, player, LibVLC) and wire `VideoWindow.CatchStray`. One class owning those, with each player passing its own options, so a fix to one can't be missed in the other. Its test: both players load, play and close as before.

### 10. Pick rules refactor, then its wiki page

The Blu-ray pick code has grown rule by rule (start-up asking, skips before/after Enter and after a pick, loops, held pick, clip matches, held-pick limits, program failure). Put the one question - what is the disc playing: menu, intro, content, extra - in one place. First a written list of every current rule, the disc and log it came from and its tests; then a replay check that feeds the saved bd_debug.log/player.log files through the new code and compares its picks with the recorded ones

The wiki page, after the refactor (Andy, 2026-12-22): A Reference page (`11-How-the-Rip-Player-Works.md`, linked from Home and 02a) covering how picks are found on DVD and Blu-ray, skips, the return to the menu, the video window handling, known limits and how to help (which logs, GitHub issues, open questions). Decided: no M and S keys (not ready to expose them), no disc names (keeps clear of copyright; describe the cases generally).

## Remux and Transcode

### 11. Run window messages review

Queued 2026-11-29 (Andy: list every circumstance first, then model the wording). The move-result lines ("Move skipped…"), the "Files Already in Completed" box buttons (Yes/No read as stop after the overwrite box), a Test Mode "Seeking to 10:00…" line, and "--- Complete ---" printed after a failed file.

### 12. View Command's quality flags

It builds with the current Preferences flags (what saving gives), not the record's flags (what a run uses) — a future question Andy wants to return to (2026-11-29).

### 13. Replace robocopy

With a copy done in the app (a stream copy with its own progress). Raised by Andy 2026-11-29; kept out of group H to keep that change small.

### 14. Default and Forced checkboxes

They are read-only now; make them changeable (IsDefault, IsForced).

### 15. CPU encoding (x264, x265)

Rough implementation next, followed by design discussion on how to handle encode method selection (NVENC vs QSV vs CPU) in the UI.

### 16. Resolution dropdown

Waits for scaling in ffmpeg.

### 17. HDR10+ passthrough

Shelved pending implementation; visual flag (blue cell #3498DB) implemented at probe time for identification.

### 18. Intel fallback decoder

Revisit what is used for a format with no Intel decoder listed. Intel only since 2026-12-16: NVIDIA names the decoder after the codec.

### 19. Frame captures for comparing source and transcode

Time definition input for frame captures at same timestamp for source vs transcode.

### 20. robocopy verbose logging

Deferred until its value is clear. Goes away if 13 is done.

### 28. Files saved for the other GPU

Tabled for a later version (Andy, 2026-12-29); it stays as it is until then. GPU Vendor decides for the whole app, and a file saved for the other vendor is red and won't run until it is saved again. The questions for later: whether a file may run on the GPU it was saved for, so one run could use both; whether the app checks which GPUs the PC has; and whether all the red files could be updated at once instead of one by one.

## Whole app

### 21. Spell checker for typed names

Windows' own, which WPF text boxes can turn on: a squiggle and suggestions on right-click, in Rip's Name column and disc name box and Remux's Rename box. It only points words out, since real names will be flagged too.

### 22. Completed Items window

Andy, 2026-11-26. A File menu item that lists the current mode's `Completed\` folder with name, size and date moved. Tick items, then Restore (never overwrites) or Delete (permanent, behind a confirm; in Rip the disc's record and logs stay). Undecided: whether the window follows the selected mode or has a switch of its own. Part of the larger file management Andy wants later (2026-12-17).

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
| AO-T3 | Leaving Remux closes the Play window | To run |
| AO-T4 | Both players as before | To run |
| AW-T4 | Subtitle Edit stays open when the app closes | To run |
| AM-T4 | An ignored jump on a DVD goes to the menu | Passes when it is seen; can't be made to happen |
| AO-T5 | A picture left in VLC's own window is shown again | Passes when it is seen; can't be made to happen |
| AQ-T3 | A blocked menu call, and a second failure | Passes when it is seen; can't be made to happen |
| AF-T4 | Publishing the wiki | Looks finished: published with 2.0.0 |
| AT-T1, AT-T2 | Blues Brothers resolution labels | Look finished: the files have the right labels |
| AY-T2 | A cartoon picks and rips as before | Passed 2026-12-27; only the table at the top of the plan still says pending |
| W-T1 | The next Blu-ray rip isn't rejected for size | Looks finished: no Blu-ray title rejected in the logs |

## Closed

| # | Item | Closed |
| --- | --- | --- |
| 3 | Tearing in a transcode of A View to a Kill | 2026-12-29: played fine after the refresh rate change (Andy). It was the playback (G-SYNC), not the file |
| 2 | H.264 output from a 10-bit source | 2026-12-29: a Bit Depth dropdown for HEVC and H.264 (BL-T3 to BL-T5) |
| 1 | Intel presets | 2026-12-29: each GPU vendor's files get that vendor's own list (BL-T7) |
| 4 | Auto-move testing | 2026-12-29: the last case passed (BL-T1) |
