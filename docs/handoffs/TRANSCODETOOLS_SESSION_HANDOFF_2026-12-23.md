# TranscodeTools - Session Handoff

**Date:** 2026-12-23, morning (the session ran 2026-12-21 to 2026-12-23)
**Home:** `C:\Users\andy\source\repos\Transcode-Tools`. Also needed: `F:\rips` (backups, logs, each disc's
`disc.json`) and `H:\Video` (rip output).
Nothing from this session is committed yet: everything since `bb31ec0` is in the working tree.

---

## Pick up here

1. **Decide the `bd_debug.log` lock fix (Andy's call, A, B or both, and in which order).** Measured 2026-12-22:
   the player could not start ("bd_debug.log ... being used by another process"). The holder was a leftover
   `java.exe` that MakeMKV started for a BD-J disc (rip logs: "Using Java runtime from ...\Eclipse
   Adoptium\jre-21...\java.exe"), still running after makemkvcon and the app had exited. Most likely it got the
   log's handle passed down from the app (the player had libbluray's log open) through makemkvcon; that part is
   not measured.
   - **A. A log per run** (`bd_debug_<pid>.log`, old ones deleted when they can be): a locked leftover can never
     stop the player. `VlcStart`, `BdLogReader`.
   - **B. Start makemkvcon in a Windows job object** that ends its children when the job closes: no leftover
     java.exe after a rip, a cancel or the app exiting. `MakeMkvRip`, and the info run the same way.
   - C (rejected for now): replace .NET's process start to stop handle inheritance. Most code, A and B cover it.
2. **Discuss: a "Run Info again" action on a disc row.** Today Info only runs after a backup, or at start-up
   for a disc with no `disc.json`; a fresh run builds a new record and drops the match and names. Any fix to
   the info check hits this (Picard S2 D3, 2026-12-23: `disc.json` was renamed aside so Info would run, and
   Andy re-named). The idea to discuss: keep the identity and the names of titles that are still there,
   matched by playlist. Not designed; talk it through before writing anything.
3. **Waiting on Andy's tests** (all in `docs\Test_Plan.md` and the task panel):
   - AO-T4 Play-window half (both players as before)
   - AS-T2 another DVD lists its titles as before
   - AT-T1, AT-T2 Blues Brothers labels: the folder and DOM's rip.log show the expected result; Andy to call it
   - AT-T3 a main title already there is still asked about; AT-T4 a TV disc as before
   - AU-T1, AU-T2 Rip Disc / Cancel during a load (built 2026-12-22, in the current build)
   - AV-T3 rule (a) as before on 101_DALMATIANS_DE

## What this session built (all in the working tree)

- VLC pop-out window: hidden and the video restarted into the player (AO). Known Issue filed for the flash.
- Blu-ray picks: clip-playlist match, rule (a) (AP); no held pick during start-up, time-search content never
  taken as a menu (AR); application exception -> back to the menu with a message box (AQ).
- DVD angles: rows for angle 2+ skipped, angle 1 used (AS).
- Resolution labels on Rip's main titles and editions (`-2160p`, `-1080p`); extras keep the best copy in the
  order 1080p, 2160p, 720p, 576p, 480p, ties keep the first, never asked (AT). New files `ResolutionLabel.cs`,
  `Ripping\MkvVideoSize.cs`; `TitleRecord.VideoSize` from the info run.
- A Load Disc still waiting is cancelled by any close of the player (AU).
- `MplsPlaylist.MainClip()`: shared by rule (a) and the info check; a clip row can be checked against a
  playlist it is the main clip of (AV, Picard S2 D3's extras).

## Loose ends to know about

- **Compile check:** the 10-20 handoff says a .NET SDK can be installed in the cloud container to compile
  before handing over. This session didn't, and a wrong class name (`TitleNaming.SuffixOf`) reached Andy's
  build. Do the compile check.
- **Record backouts on `F:\rips\Rip`:** `disc.json.before-2026-12-22` on the seven discs reset for the re-rip,
  and `disc.json.before-AV` on Picard S2 D3. Delete when Andy is satisfied (deletion needs his say-so).
- BLUESBROTHERS_UPK1's edition is named "Exteneded" (typo); Andy left it; Plex shows it apart from DOM's
  "Extended".
- Backlog items filed in the reference doc this session: Rip output safety, keep the PC awake, shared VLC
  player class, pick-rules refactor (last), wiki page on the rip player (after the refactor; no disc names).
