# TranscodeTools Test Plan

The one record of what has been tested, how, and what came of it. Every decision in
`Player_Integration_Plan.md` made from 2026-11-27 on carries the ID of the test that covers it, so a
decision with no test is visible.

Each test reads:
1. **Name**
2. **Description** — what it checks, and the decision it covers
3. **Steps** — setup first, ending with what to expect
4. **Result** — PASSED or FAILED with the date. A pass is one line, nothing more
5. **Remediation** — only if it failed
6. **Changed steps** — only if the rerun differed
7. **Rerun result** — only if there was a rerun

A test is PASSED only once Andy has run it on Reliant; built but unrun is PENDING.

Test data: `F:\rips` (Backup folder: ISO\, Rip\, Logs\, Completed\) and `F:\remux_test` (Output).
Discs: THE_CENTENNIAL, SB30NNW1 (DVD); BLUES_BROTHERS_DOM, LEGEND OF DRUNKEN MASTER,
LOGICAL_VOLUME_ID, SPYxFAMILY_P1_D1, STAR TREK PICARD S1 D1, 1776,
1SCORPION_KING_2KULL_CONQUEROR (Blu-ray). Backups Claude makes for a test are named
`*.before-<group>` and removed when the group passes.

## Summary

| ID | Name | Result | Date |
|----|------|--------|------|
| A-T1 | Settings: one bad value | PASSED | 2026-11-27 |
| A-T2 | Settings: file cut off part way | PASSED | 2026-11-27 |
| A-T3 | Apply that can't save | PASSED | 2026-11-27 |
| A-T4 | Complete that can't save | PASSED on rerun | 2026-11-27 |
| A-T5 | player.log can't be written | PASSED | 2026-11-27 |
| A-T6 | Remux / Transcode as before | PASSED | 2026-11-27 |
| B-T1 | Complete off until names are saved | PASSED | 2026-11-27 |
| B-T2 | Unmatched warning; rip through its own folder | PASSED | 2026-11-27 |
| B-T3 | Two discs ripping at once | PASSED | 2026-11-27 |
| B-T4 | Two titles of one disc at once | PASSED | 2026-11-27 |
| B-T5 | Cancel mid-rip | PASSED on rerun | 2026-11-27 |
| B-T6 | Remux skips Ripping\ | PASSED | 2026-11-27 |
| C-T1 | Backup refused while the disc is in the player | PASSED | 2026-11-27 |
| C-T2 | "Processed before" from the logs | PASSED | 2026-11-27 |
| C-T3 | Older backup already in Completed | PASSED | 2026-11-27 |
| D-T1 | Remux Cancel leaves other programs alone | PASSED | 2026-11-27 |
| D-T2 | Title case skips 3-digit and multi-episode files | PASSED | 2026-11-27 |
| E-T1 | Title contents recorded | PASSED | 2026-11-27 |
| E-T2 | Cleanup changed nothing visible | PASSED | 2026-11-27 |
| F-T1 | Naming locked until Find | PASSED | 2026-11-27 |
| F-T2 | Find a movie | PASSED | 2026-11-27 |
| F-T3 | No match line | PASSED | 2026-11-27 |
| F-T4 | A TV pick is recorded as TV | PASSED | 2026-11-27 |
| G-T1 | A show's episode list is read and saved | PASSED | 2026-11-27 |
| G-T2 | Picking episodes | PASSED on rerun | 2026-11-27 |
| G-T3 | Special, extra, typed episode | PASSED on rerun | 2026-11-28 |
| G-T4 | Complete rips into show and season folders | PASSED | 2026-11-28 |
| G-T5 | TV disc with no match | PASSED | 2026-11-28 |
| G-T6 | Played opens the episode list; one season per disc | PASSED on rerun | 2026-11-28 |
| G-T7 | Did you mean | PASSED | 2026-11-28 |
| G-T8 | Names that don't fit a TV disc | PASSED on rerun | 2026-11-28 |
| G-T9 | Two-seasons message wording | PASSED | 2026-11-28 |
| G-T10 | Rip progress shows only the saving bar | PASSED | 2026-11-28 |
| G-T11 | Load Disc rereads the disc's record | PASSED | 2026-11-28 |
| G-T12 | Play All rule on a TV disc | PASSED | 2026-11-28 |
| G-T13 | Only the season that ran moves | PASSED | 2026-11-28 |
| G-T14 | A later disc merges; only the files that ran move | PASSED | 2026-11-28 |
| G-T15 | Empty folders are removed after the last files move | PASSED | 2026-11-28 |
| G-T16 | Clash, answered No | PASSED | 2026-11-28 |
| G-T17 | Clash, answered Yes | PASSED | 2026-11-28 |
| G-T18 | A movie folder moves as before | PASSED | 2026-11-28 |
| H-T9 | Old .txt settings: Delete is the default | PASSED | 2026-11-29 |
| H-T1 | Settings saved as JSON; run goes through Processing\ | PASSED | 2026-11-29 |
| H-T2 | Overwrite box: Enter cancels, nothing runs | PASSED on rerun | 2026-11-29 |
| H-T3 | Continue, then Cancel mid-file: old output untouched | PASSED | 2026-11-29 |
| H-T4 | Continue replaces; Completed\ box second, Enter = No | PASSED | 2026-11-29 |
| H-T5 | Transcode Test Mode through Processing\ | PASSED | 2026-11-29 |
| H-T6 | View Command compares with the saved record | PASSED | 2026-11-29 |
| H-T7 | Processing\ hidden from the folder list | PASSED | 2026-11-29 |
| H-T8 | Rip's job-start boxes default to Cancel | PASSED | 2026-11-29 |
| H-T10 | Saved for the other GPU: red, greyed, Show Files locked | PASSED | 2026-11-29 |
| H-T11 | Record names a track the file doesn't have | PASSED | 2026-11-29 |
| H-T12 | A run uses the record's own quality flags | PASSED | 2026-11-29 |
| I-T1 | Closing the app with a disc loaded | PASSED | 2026-11-30 |
| I-T2 | Season asked on Find; episodes bound to it | PASSED | 2026-11-30 |
| I-T3 | Specials disc: specials and extras only | PASSED | 2026-11-30 |
| I-T4 | No match TV disc: season typed | PASSED | 2026-11-30 |
| I-T5 | Disc saved before the season was asked | PASSED | 2026-11-30 |
| I-T6 | DVD title contents from the IFO cells | PASSED | 2026-11-30 |
| J-T1 | Preferences: Discs ripped at once | PASSED | 2026-12-01 |
| J-T2 | Second disc queued, then rips by itself | PASSED | 2026-12-01 |
| J-T3 | Cancel a queued disc | PASSED on rerun | 2026-12-01 |
| J-T4 | Raising the limit starts a queued disc | PASSED | 2026-12-01 |
| J-T5 | Disc list layout | PASSED | 2026-12-01 |
| J-T6 | Complete ends with no message box | PASSED | 2026-12-01 |
| J-T7 | Failed title: red row and View log | PASSED | 2026-12-01 |
| J-T8 | List headers don't highlight | PASSED | 2026-12-01 |
| J-T9 | Moving ISO shown before the disc leaves | PASSED | 2026-12-01 |
| K-T1 | OK boxes in the app's look | PASSED | 2026-12-01 |
| K-T2 | OK box over another dialog (Season) | PASSED | 2026-12-01 |
| K-T3 | Question with a named button | PASSED | 2026-12-01 |
| K-T4 | Apply asks Save | PASSED | 2026-12-01 |
| K-T5 | Overwrite question, Cancel the default | PASSED | 2026-12-01 |
| K-T6 | Icons and dark title bars | PASSED | 2026-12-01 |
| L-T1 | Overwrite box first, Cancel rips nothing | PASSED | 2026-12-01 |
| L-T2 | Continue, then the rip confirm | PASSED | 2026-12-01 |
| L-T3 | Nothing to overwrite: Confirm | PASSED | 2026-12-01 |
| L-T4 | Remux's overwrite box unchanged | PASSED | 2026-12-01 |
| M-T8 | First start: settings beside the exe, at defaults | PASSED | 2026-12-04 |
| M-T9 | A folder the app can't write to | PASSED | 2026-12-04 |
| M-T1 | Info run: one log per disc, raw lines dropped, Show Output live | PASSED | 2026-12-04 |
| M-T6 | Window menu, rolling output, the note | PASSED | 2026-12-04 |
| M-T6b | Complete ends the disc's output | PASSED | 2026-12-04 |
| M-T6c | The note and View Log check for logs | PASSED | 2026-12-04 |
| M-T1b | Player and naming logs | PASSED | 2026-12-04 |
| M-T3 | A failed rip with logging on: View log | PASSED | 2026-12-07 |
| M-T3b | A failed rip with logging off: Show Output, nothing written | PASSED | 2026-12-07 |
| M-T4 | Verbose: raw lines in info.log | PASSED | 2026-12-07 |
| M-T5 | Verbose: player Debug lines, bd_debug.log and vlc.log | PASSED | 2026-12-07 |
| M-T2 | Backup: backup.log and "processed before" | PASSED | 2026-12-07 |
| M-T2b | "Processed before" with logging off | PASSED | 2026-12-07 |
| M-T10 | Remux logs unchanged | PASSED | 2026-12-07 |
| M-T11 | Help -> User Guide | PASSED | 2026-12-07 |
| M-T12 | Preferences: Cancel undoes the move box too | PASSED | 2026-12-07 |
| N-T1 | Old records keep their match | PASSED | 2026-12-08 |
| N-T2 | A save writes the new shape | PASSED on rerun | 2026-12-08 |
| N-T3 | A new match is saved with its source | PASSED | 2026-12-08 |
| O-T1 | Starting through the first Java load | PASSED | 2026-12-08 |
| O-T2 | Stop while Starting | PASSED | 2026-12-08 |
| P-T1 | M and S on Drunken Master's start-up run | PASSED | 2026-12-08 |
| P-T2 | Start-up asking after Enter: Drunken Master | PASSED | 2026-12-08 |
| P-T3 | Picks unaffected: Blues Brothers | PASSED | 2026-12-08 |
| P-T4 | Start-up skip: Blues Brothers' movie pick | PASSED on rerun | 2026-12-08 |
| P-T5 | Start-up skip: Drunken Master | PASSED on rerun | 2026-12-08 |
| P-T6 | Start-up skip: Picard unchanged | PASSED | 2026-12-08 |
| P-T7 | After the pick: Blues Brothers' bumper 00012 | PASSED | 2026-12-08 |
| P-T8 | After the pick: Picard's menu left alone | PASSED | 2026-12-08 |
| P-T9 | After the pick: Drunken Master unchanged | PASSED | 2026-12-08 |
| P-T10 | Before the first Enter: Picard's start-up | PASSED | 2026-12-08 |
| P-T11 | Before the first Enter: Blues Brothers' menu seen to loop | PASSED on rerun | 2026-12-08 |
| P-T12 | Before the first Enter: Drunken Master unchanged | PASSED | 2026-12-08 |
| Q-T1 | Old settings keep the TMDB token | PASSED | 2026-12-08 |
| Q-T2 | Sources box: keys in the rows, Set checks, Remove, order, Cancel | PASSED on rerun | 2026-12-08 |
| Q-T3 | Find a show on TheTVDB | PASSED | 2026-12-08 |
| Q-T4 | Search the next source | PASSED | 2026-12-08 |
| Q-T5 | A TheTVDB movie takes its TMDB tag | PASSED | 2026-12-08 |
| Q-T6 | Multiple Titles row: movies, next source | PASSED on rerun | 2026-12-08 |
| Q-T7 | An old match reads "read: unknown" | PASSED | 2026-12-09 |
| Q-T8 | About box credits | PASSED | 2026-12-09 |
| Q-T9 | No active source | PASSED | 2026-12-09 |
| Q-T10 | TheTVDB refuses the key | PASSED | 2026-12-09 |
| Q-T11 | TMDB first, as before | PASSED | 2026-12-09 |
| R-T1 | The box in Find's list | PASSED | 2026-12-09 |
| R-T2 | Naming across seasons | PASSED | 2026-12-09 |
| R-T3 | A listed show comes up ticked; Cancel keeps everything | PASSED | 2026-12-09 |
| R-T4 | Remove in Preferences; a named disc keeps its answer | PASSED on rerun | 2026-12-09 |
| R-T5 | Unticking takes a show off the list | PASSED | 2026-12-09 |
| R-T6 | No box on a Multiple Titles row | PASSED | 2026-12-09 |
| R-T7 | Find asks the match's source first | PASSED | 2026-12-09 |
| S-T1 | Find reads the DVD order | PASSED on rerun | 2026-12-09 |
| S-T2 | The first pick narrows the other rows | PASSED | 2026-12-09 |
| S-T3 | Show every season | PASSED | 2026-12-09 |
| S-T4 | Clearing the rows that set the disc | PASSED | 2026-12-09 |
| S-T5 | Apply saves the disc | PASSED on rerun | 2026-12-09 |
| S-T6 | DVD seasons in the season box | PASSED on rerun | 2026-12-09 |
| S-T7 | One DVD season per disc | PASSED | 2026-12-09 |
| T-T1 | The blank line on an unsaved row | PASSED | 2026-12-15 |
| T-T2 | Clearing a saved, ripped title | PASSED | 2026-12-15 |
| T-T3 | A type with no name is refused | PASSED | 2026-12-15 |
| T-T4 | Multiple Titles row | PASSED | 2026-12-15 |
| U-T1 | Title metadata in View Command | PASSED | 2026-12-15 |
| U-T2 | Title metadata, whole chain | PASSED | 2026-12-17 |
| V-T1 | Cancel, then finish a DVD | PASSED on rerun | 2026-12-15 |
| V-T2 | A Blu-ray and a DVD at once | PASSED | 2026-12-15 |
| V-T3 | MakeMKV refuses the connection | PASSED | 2026-12-15 |
| W-T1 | The next Blu-ray rip | PASSED | 2026-12-29 |
| X-T1 | Rename a disc whose label is used | PASSED | 2026-12-15 |
| X-T2 | A name being backed up | PASSED | 2026-12-15 |
| Y-T1 | The published app plays discs | PASSED on rerun | 2026-12-15 |
| Z-T1 | Start-up asks for nothing | PASSED | 2026-12-15 |
| Z-T2 | Remux asks for its tools | PASSED | 2026-12-15 |
| Z-T3 | Transcode asks for ffmpeg only | PASSED | 2026-12-15 |
| Z-T4 | Backup asks for MakeMKV | PASSED | 2026-12-15 |
| Z-T5 | Subtitle Edit's button, and a run | PASSED | 2026-12-15 |
| Z-T6 | Rip finds MakeMKV by itself | PASSED | 2026-12-15 |
| Z-T7 | A wrong path, found elsewhere | PASSED | 2026-12-15 |
| Z-T8 | Where buttons, and nothing found | PASSED | 2026-12-15 |
| Z-T9 | Rip Disc's check comes first | PASSED | 2026-12-15 |
| AA-T1 | Three clicks select the line | PASSED | 2026-12-15 |
| AB-T1 | M and S in Debug | PASSED | 2026-12-15 |
| AB-T2 | M and S off in Release | PASSED | 2026-12-15 |
| AB-T3 | Release with --player-keys | PASSED | 2026-12-15 |
| AC-T1 | No Java: the box | PASSED | 2026-12-15 |
| AC-T2 | Java on PATH only | PASSED | 2026-12-15 |
| AC-T3 | Java as normal | PASSED | 2026-12-15 |
| AD-T1 | DVDs with our own plugin | PASSED | 2026-12-15 |
| AD-T2 | The plugin and licenses in a publish | PASSED | 2026-12-17 |
| AE-T1 | The play window's controls | PASSED | 2026-12-15 |
| AE-T2 | Audio and subtitle tracks | PASSED | 2026-12-15 |
| AE-T3 | Another file, and closing | PASSED | 2026-12-15 |
| AE-T4 | Play first, then a Blu-ray | PASSED | 2026-12-15 |
| AF-T1 | Title case rules | PASSED | 2026-12-16 |
| AF-T2 | Subtitle order | PASSED | 2026-12-16 |
| AF-T3 | Always Convert to HEVC | PASSED, replaced by BP-T1 and BP-T2 | 2026-12-16 |
| AF-T4 | Publishing the wiki | PASSED | 2026-12-17 |
| AF-T5 | Burning: text greyed out, deinterlacing | PASSED | 2026-12-16 |
| AF-T6 | Resolution label by width | PASSED | 2026-12-16 |
| AF-T7 | Files in a show's own folder | PASSED | 2026-12-16 |
| AF-T8 | Burning into 1080p: no green bar | PASSED | 2026-12-16 |
| AF-T9 | HDR10 is kept | PASSED | 2026-12-16 |
| AF-T10 | A DVD that names its color format late | PASSED | 2026-12-16 |
| AF-T11 | A whole Blu-ray film with a burned subtitle | PASSED | 2026-12-16 |
| AF-T12 | Burning into H.264 output | PASSED | 2026-12-16 |
| AG-T1 | A flood of errors | PASSED | 2026-12-16 |
| AG-T2 | Remux and copy output | PASSED | 2026-12-16 |
| AG-T3 | Verbose logging output | PASSED | 2026-12-16 |
| AG-T4 | The cancel message | PASSED | 2026-12-16 |
| AH-T1 | ffmpeg 9.1: four test files | PASSED | 2026-12-16 |
| AH-T2 | ffmpeg 9.1: a whole Blu-ray burn | PASSED | 2026-12-16 |
| AI-T1 | Row colors and short files | PASSED on rerun | 2026-12-17 |
| AI-T6 | Files under their folders | PASSED | 2026-12-17 |
| AI-T2 | Refresh, and Cancel adds no color | PASSED | 2026-12-17 |
| AI-T3 | Short file in verbose logging | PASSED | 2026-12-17 |
| AI-T4 | The move settings | PASSED | 2026-12-17 |
| AI-T5 | Purple in Remux | PASSED | 2026-12-17 |
| AJ-T1 | More information: Preferences | PASSED | 2026-12-17 |
| AJ-T2 | More information: no lookup source | PASSED | 2026-12-17 |
| AK-T1 | 2.0.0: opens on a clean PC | PASSED | 2026-12-17 |
| AK-T2 | 2.0.0: missing tools message | PASSED | 2026-12-17 |
| AK-T3 | 2.0.0: a DVD plays | PASSED | 2026-12-17 |
| AK-T4 | 2.0.0: a Blu-ray plays | PASSED | 2026-12-17 |
| AK-T5 | 2.0.0: a transcode on Reliant | PASSED | 2026-12-17 |
| AL-T1 | Backup by drive letter: DVD | PASSED (rerun) | 2026-12-18 |
| AL-T2 | Backup by drive letter: Blu-ray | PASSED | 2026-12-18 |
| AL-T3 | Backup by drive letter: two drives, both orders | PASSED (D: first only) | 2026-12-18 |
| AL-T4 | Backup by drive letter: a drive added | PASSED | 2026-12-18 |
| AM-T1 | DVD jump: the jump takes | PASSED | 2026-12-18 |
| AM-T2 | DVD jump: an ignored jump goes to the menu | PASSED (rerun) | 2026-12-18 |
| AM-T3 | DVD jump: the menu command | PASSED | 2026-12-18 |
| AM-T4 | DVD jump: judged by the return to the menu | PENDING | |
| AM-T5 | DVD jump: 5 s before the end (experiment) | PASSED | 2026-12-18 |
| AM-T6 | DVD jump: 3 s before the end (experiment) | PASSED | 2026-12-18 |
| AM-T7 | DVD jump: a title the disc starts after the pick | PASSED | 2026-12-19 |
| AN-T1 | Thunderbolts loads | PASSED | 2026-12-20 |
| AN-T2 | A title that failed the check shows amber | PASSED | 2026-12-20 |
| AN-T3 | Info finishes with MakeMKV's Java left running | PASSED | 2026-12-20 |
| AN-T4 | Blu-ray start-up ends at the menu | PASSED | 2026-12-20 |
| AN-T5 | A Blu-ray extra that blocks time search is picked | PASSED | 2026-12-20 |
| AN-T6 | A held pick is skipped like every other pick | PASSED | 2026-12-20 |
| AO-T1 | A popped-out picture comes back by itself | PASSED | 2026-12-22 |
| AO-T2 | The disc stays where it was | PASSED | 2026-12-22 |
| AO-T3 | Leaving Remux closes the Play window | PASSED | 2026-12-30 |
| AO-T4 | Both players as before | PASSED | 2026-12-30 |
| AO-T5 | A picture left in VLC's window is shown again | PENDING | |
| AP-T1 | 101 Dalmatians' first bonus feature is picked | PASSED | 2026-12-22 |
| AP-T2 | 101 Dalmatians' start-up after the language pick | PASSED | 2026-12-22 |
| AP-T3 | Picks as before | PASSED | 2026-12-22 |
| AQ-T1 | Blues Brothers UHD's movie goes back to the menu by itself | PASSED | 2026-12-22 |
| AQ-T2 | Other discs as before | PASSED | 2026-12-22 |
| AQ-T3 | A blocked call, and a second failure | PENDING | |
| AR-T1 | G51's first load shows no Played box | PASSED | 2026-12-22 |
| AR-T2 | G51's movie is the pick | PASSED | 2026-12-22 |
| AR-T3 | Other held picks as before | PASSED | 2026-12-22 |
| AS-T1 | TOY_STORY_5_DISC2 loads | PASSED | 2026-12-22 |
| AS-T2 | Other DVDs as before | PASSED | 2026-12-23 |
| AT-T1 | Blues Brothers UHD's main title is -2160p | PASSED | 2026-12-29 |
| AT-T2 | Blues Brothers DOM beside it | PASSED | 2026-12-29 |
| AT-T3 | A main title already there is asked about | PASSED | 2026-12-23 |
| AT-T4 | A TV disc as before | PASSED | 2026-12-23 |
| AU-T1 | Rip Disc straight after Load Disc | PASSED | 2026-12-23 |
| AU-T2 | Load and Cancel as before | PASSED | 2026-12-23 |
| AV-T1 | Picard S2 D3's features checked | PASSED | 2026-12-23 |
| AV-T2 | Picard S2 D3's feature picks name their titles | PASSED | 2026-12-23 |
| AV-T3 | Rule (a) as before | PASSED | 2026-12-23 |
| AW-T1 | Closing the app during an info run | PASSED | 2026-12-23 |
| AW-T2 | An info run leaves no java.exe | PASSED | 2026-12-23 |
| AW-T3 | A held Blu-ray log doesn't stop the player | PASSED | 2026-12-23 |
| AW-T4 | Subtitle Edit stays open | PASSED | 2026-12-30 |
| AW-T5 | A rip as before | PASSED | 2026-12-23 |
| AX-T1 | Weird Al's title 3 listed as 3.1 and 3.2 | PASSED | 2026-12-23 |
| AX-T2 | Each menu button picks its own part | PASSED | 2026-12-23 |
| AX-T3 | Both parts rip | PASSED | 2026-12-23 |
| AX-T4 | Another DVD as before | PASSED | 2026-12-23 |
| AY-T1 | Looney Tunes discs' info completes | PASSED | 2026-12-23 |
| AY-T2 | A cartoon picks and rips as before | PASSED | 2026-12-27 |
| BF-T1 | Chuck Jones, joined and run | PASSED | 2026-12-28 |
| BF-T2 | Deleting settings, and Separate | PASSED | 2026-12-28 |
| BF-T3 | Shift, Rename, and a name in use | PASSED | 2026-12-28 |
| BF-T4 | Files that can't be joined | PASSED | 2026-12-28 |
| BF-T5 | Different setup, joined anyway | PASSED | 2026-12-28 |
| BF-T6 | The play window closes at the end | PASSED | 2026-12-28 |
| BF-T7 | Cutting the credits, and Preview Join | PASSED on rerun | 2026-12-28 |
| BG-T1 | Numbers with letters on them | PASSED | 2026-12-28 |
| BH-T1 | Different frame rates, joined | PASSED | 2026-12-28 |
| BH-T2 | Different frame rates, transcoded | PASSED | 2026-12-28 |
| BI-T1 | Split by chapters, and naming | PASSED | 2026-12-29 |
| BI-T2 | Leave Out, Combine, and the play window | PASSED | 2026-12-29 |
| BI-T3 | Running a split | PASSED | 2026-12-29 |
| BI-T4 | Splitting by hand, and Undo Split | PASSED | 2026-12-29 |
| BI-T5 | Changing one split file's type | PASSED | 2026-12-29 |
| BI-T6 | Changing the main file's type | PASSED | 2026-12-29 |
| BI-T7 | Types change by right-click only, and the selection after Split | PASSED | 2026-12-29 |
| BI-T8 | A type typed in a name is just part of it | PASSED | 2026-12-29 |
| BJ-T1 | A run cut off, and Continue | PASSED | 2026-12-29 |
| BJ-T2 | A backup cut off | PASSED | 2026-12-29 |
| BJ-T3 | Cancel in the box | PASSED | 2026-12-29 |
| BK-T1 | A rip cancelled, then Rip Disc again | PASSED | 2026-12-29 |
| BK-T2 | A rip cut off, and Continue | PASSED | 2026-12-29 |
| BK-T3 | A finished disc moves into place together | PASSED | 2026-12-29 |
| BL-T1 | Cancel while a finished folder is moving | PASSED | 2026-12-29 |
| BL-T2 | Bit depth is shown | PASSED | 2026-12-29 |
| BL-T3 | H.264 from a 10-bit source comes out 8-bit | PASSED | 2026-12-29 |
| BL-T4 | HEVC in 8-bit, and the locks | PASSED | 2026-12-29 |
| BL-T5 | A burn into 10-bit H.264 | PASSED | 2026-12-29 |
| BL-T6 | The run lists only the tracks it uses | PENDING | |
| BL-T7 | The preset list goes by the GPU vendor | PASSED | 2026-12-29 |
| BM-T1 | The two settings, and extras in two columns | PASSED | 2026-12-30 |
| BM-T2 | A disc already in waits, one put in starts | PASSED | 2026-12-30 |
| BM-T3 | Cancel leaves the disc alone | PASSED | 2026-12-30 |
| BM-T4 | Two discs that each need a box | PASSED | 2026-12-30 |
| BM-T5 | Leaving Rip mode | PASSED | 2026-12-30 |
| BM-T6 | Eject by right-click | PASSED | 2026-12-30 |
| BM-T7 | A mounted ISO is left alone | PASSED | 2026-12-30 |
| BM-T8 | A disc put in before a Backup Directory is chosen | PASSED on rerun | 2026-12-30 |
| BM-T9 | No Eject for a mounted ISO | PASSED | 2026-12-30 |
| BO-T1 | View Command: Transcode | PASSED | 2026-12-30 |
| BO-T2 | View Command: Remux | PASSED | 2026-12-30 |
| BO-T3 | View Command: settings that can't be used | PASSED | 2026-12-30 |
| BP-T1 | Always Convert to HEVC on: the format is locked | PASSED | 2026-12-30 |
| BP-T2 | Always Convert to HEVC off: the row decides | PASSED | 2026-12-30 |
| BQ-T1 | A Remux file with nothing saved is copied | PASSED | 2026-12-30 |
| BQ-T2 | Cancel stops a copy | PASSED on rerun | 2026-12-30 |

## Group A — Error handling (code review 2026-11-27: items 3, 6, 11, 12, 13)

Not tested: the app-wide unexpected-error handler itself; it needs a deliberately planted fault.

### A-T1 — Settings: one bad value
- **Description:** a settings.json with one unreadable value keeps every other setting (item 11).
- **Steps:** real settings.json backed up as `settings.json.before-groupA`; `RecentFolderHistorySize`
  set to `"six"`. Start the app. Expect: a "Settings Recovered" box listing only
  RecentFolderHistorySize and naming the kept `settings.json.bad-<date>`; Preferences opens with
  every tool path and the TMDB token intact.
- **Result:** PASSED 2026-11-27

### A-T2 — Settings: file cut off part way
- **Description:** a settings.json cut off mid-write keeps every setting before the cut (item 11).
- **Steps:** settings.json cut off inside the TitleCaseAcronyms list. Start the app; Cancel
  Preferences. Expect: the box lists TitleCaseAcronyms and every later setting, none of the tool
  paths. Real settings.json restored afterwards.
- **Result:** PASSED 2026-11-27

### A-T3 — Apply that can't save (THE_CENTENNIAL)
- **Description:** Apply writes disc.json first; a failed save keeps every change showing and
  writes no naming.log line (item 3).
- **Steps:** a folder named `disc.json.tmp` in `Rip\THE_CENTENNIAL\` blocks the save. Load Disc;
  title 1 Featurette "Test Apply"; Apply, Yes. Expect: "Apply Failed — Nothing was saved"; Apply
  stays enabled; the row keeps "Test Apply"; no naming.log line. Remove the block; Apply again.
  Expect: "Saved 1 name." and one naming.log line.
- **Result:** PASSED 2026-11-27

### A-T4 — Complete that can't save (Scorpion King)
- **Description:** when Complete's save fails after the ISO has moved, the ISO is moved back and the
  disc stays not complete (item 13).
- **Steps:** Load Disc, Edit; `disc.json.tmp` blocks the save. Complete, Confirm. Expect: "was not
  marked complete: its record could not be saved"; the ISO ends in ISO\; record not complete.
  Remove the block; Complete, Confirm. Expect: completes, ISO to Completed\, disc leaves the list.
- **Result:** FAILED as a test 2026-11-27 — the move to Completed was off, so the ISO move-back
  never ran.
- **Remediation:** `DisableMoveCompleted` was still true from the 2026-11-26 move-off test. Andy
  turned the move on (it stays on).
- **Changed steps:** the move to Completed turned on in Preferences first; steps otherwise the same.
- **Rerun result:** PASSED 2026-11-27

### A-T5 — player.log can't be written (Blues Brothers)
- **Description:** a player.log that can't be written is reported and the disc still plays; the
  Blu-ray log reader works from `%LocalAppData%\TranscodeTools` (items 6, 12).
- **Steps:** player.log in the disc's log folder replaced by a folder. Load Disc; pick a title with
  Enter; Stop. Expect: status line "player.log could not be written, so player logging stopped for
  this disc"; the disc plays; the Played box appears.
- **Result:** PASSED 2026-11-27

### A-T6 — Remux / Transcode as before
- **Description:** group A changes nothing in Remux or Transcode.
- **Steps:** Remux, Input H:\Video, select a movie; switch to Transcode and back to Rip. Expect:
  folders and tracks load as before.
- **Result:** PASSED 2026-11-27

## Group B — Complete (code review 2026-11-27: items 1, 2 and the nothing-named rule)

Records backed up as `disc.json.before-groupB` (THE_CENTENNIAL, SPYxFAMILY_P1_D1).

### B-T1 — Complete off until names are saved (THE_CENTENNIAL)
- **Description:** Complete stays disabled until the disc has names saved by Apply.
- **Steps:** Rip mode, Backup F:\rips, Output F:\remux_test, Load Disc. Expect: Complete greyed.
  Type "Centennial Test" as the disc name; title 5 (0:00:24) Featurette "Test Rip". Expect: still
  greyed. Apply, Yes. Expect: Complete on.
- **Result:** PASSED 2026-11-27

### B-T2 — Unmatched warning; rip through its own folder
- **Description:** Complete's confirm lists what has no TMDB match (item 1); the title rips through
  `<Output>\Ripping\<DISC>\t<N>\` (item 2).
- **Steps:** carry on from B-T1: Complete. Expect the confirm to list F:\remux_test\Centennial Test,
  the ISO move, and "Not matched on TMDB, so named from the typed name with no year or id:
  Centennial Test". Confirm. Expect: `F:\remux_test\Centennial Test\Test Rip-featurette.mkv`; no
  Ripping folder left; the disc completes and leaves the list.
- **Result:** PASSED 2026-11-27

### B-T3 — Two discs ripping at once
- **Description:** each disc's rip runs on its own and the two never see each other's files
  (item 2).
- **Steps:** SPYxFAMILY: disc name "Spy Test", title 9 (0:00:20) Featurette "Spy Clip", Apply.
  THE_CENTENNIAL: disc name "Centennial Test", title 2 (1:33:43) Featurette "Second Rip", Apply,
  Complete, Confirm; while it rips, SPYxFAMILY Complete, Confirm. Expect: both rows show their own
  progress at once; both finish; files in their own movie folders; no Ripping folder left.
- **Result:** PASSED 2026-11-27 (rips overlapped by about 2 s: Centennial title 2 ripped 3 GB in 7 s)

### B-T4 — Two titles of one disc at once
- **Description:** Titles ripped at once = 2 runs two of a disc's titles side by side; rip.log keeps
  each title as one block (item 2).
- **Steps:** Preferences → Rip: Titles ripped at once = 2. SPYxFAMILY titles 2 and 3 Featurette
  "Ep A", "Ep B"; Apply, Complete, Confirm. Expect: the row reads (2/2) ripping at once; both files
  in F:\remux_test\Spy Test; rip.log holds each title as one unbroken block.
- **Result:** PASSED 2026-11-27 (run on titles 3 and 4; ~300 MB/s each side by side; one unbroken rip.log block per title)

### B-T5 — Cancel mid-rip
- **Description:** Cancel deletes every running title's folder and leaves finished files alone
  (item 2).
- **Steps:** Titles ripped at once still 2. SPYxFAMILY titles 4 and 5 Featurette "Ep C", "Ep D";
  Apply, Complete, Confirm; Cancel on the row once ripping. Expect: "cancelled" message; no Ep C /
  Ep D files; no Ripping folder left; earlier files untouched. Then set Titles ripped at once back
  to 1.
- **Result:** NOT EXERCISED 2026-11-27 — Cancel landed before either MakeMKV began saving, so the
  title folders were empty; a half-written file's cleanup was not tested.
- **Remediation:** none to the code; the test was run with too short a wait.
- **Changed steps:** titles 1 (2:49:33) and 2 as "Ep C", "Ep D"; Cancel only once the row shows a
  percentage (MakeMKV writing).
- **Rerun result:** PASSED 2026-11-27 — both titles were saving ("Saving to MKV file") when
  cancelled; both folders and Ripping\ removed, no Ep C / Ep D files.

### B-T6 — Remux skips Ripping\
- **Description:** Ripping\ is in the global exclusion list (item 2).
- **Steps:** an empty `F:\remux_test\Ripping\X` folder. Remux, Input F:\remux_test. Expect: movie
  folders listed, no Ripping entry.
- **Result:** PASSED 2026-11-27

## Group C — Backup safety (code review 2026-11-27: item 7)

Records backed up as `disc.json.before-groupC` (THE_CENTENNIAL, 1776).

### C-T1 — Backup refused while the disc is in the player
- **Description:** Backup won't overwrite a backup the player has open (item 7).
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER (its disc in D:); Backup on the D: row. Expect:
  "Stop LEGEND OF DRUNKEN MASTER in the player first." Stop; Backup on D:. Expect: "already exists.
  Overwrite?" — No, nothing backed up.
- **Result:** PASSED 2026-11-27

### C-T2 — "Processed before" from the logs
- **Description:** Backup asks "processed before" from the disc's backup logs, so a disc whose ISO
  is in Completed\ is asked about, and one whose logs are purged is not (item 7).
- **Steps:** 1776 in E: (ISO in Completed\, backup.log present). Backup on E:. Expect: "1776 has
  been processed before. Back it up again?" — No. Move 1776's backup logs aside; Backup on E:.
  Expect: no question, the backup starts; Cancel it (partial backup deleted). Logs and record put
  back.
- **Result:** PASSED 2026-11-27 (superseded by M-T2b: the question is now judged from Completed\
  and the record, not the logs)

### C-T3 — Older backup already in Completed
- **Description:** a disc backed up again after it was completed is listed, and Complete asks
  before replacing the older backup in Completed\ (item 7).
- **Steps:** a dummy `Completed\THE_CENTENNIAL.iso`; reload the Backup folder. Expect:
  THE_CENTENNIAL listed. Disc name "Replace Test", title 6 (0:00:14) Featurette "Replace Clip",
  Apply, Complete. Expect: "An older backup of THE_CENTENNIAL is already in Completed. Replace it?"
  — No: "was not completed." Complete — Yes, Confirm. Expect: rips, completes, leaves the list;
  Completed\ holds the real ISO.
- **Result:** PASSED 2026-11-27

## Group D — Remux (code review 2026-11-27: items 8, 9 episode pattern)

### D-T1 — Remux Cancel leaves other programs alone
- **Description:** Remux's Cancel kills only its own process tree, not every mkvmerge, ffmpeg or
  robocopy on the PC (item 8).
- **Steps:** run `F:\rips\D_T1_outside_ffmpeg.bat` (an outside ffmpeg counting frames). Remux,
  Input F:\remux_test, Output F:\rips\remux_out_test; Run Remux on 1776 (1972) {tmdb-14902};
  Cancel once mkvmerge runs. Expect: the run stops; the outside ffmpeg keeps counting.
- **Result:** PASSED 2026-11-27 (the run wrote to F:\Remux - the output path saved in 1776's settings file, not the
  Run window's Output - and overwrote last night's finished Director's Cut remux with a 3.4 GB
  partial; see the queue)

### D-T2 — Title case skips 3-digit and multi-episode files
- **Description:** the episode pattern recognises S01E100 and S01E01E02, so title case leaves those
  files alone (item 9).
- **Steps:** `F:\remux_test\Pattern Test (2020)\Season 01\` with empty files
  "Pattern Test (2020) - s01e100 - an episode name.mkv", "... - s01e01e02 - two episodes.mkv" and
  "behind the scenes-featurette.mkv". Remux, Input F:\remux_test, select Season 01. Expect: both
  episode files keep their lower-case names; the extra becomes "Behind The Scenes-featurette".
- **Result:** PASSED 2026-11-27

## Group E — Cleanup (code review 2026-11-27: items 5, 10)

Records moved aside as `disc.json.before-groupE` (SPYxFAMILY_P1_D1, STAR TREK PICARD S1 D1) so
their info runs again.

### E-T1 — Title contents recorded
- **Description:** the info run records, per Blu-ray title, the other titles its playlist plays in
  full, shown in the tooltip; the runtime play-all guess is gone (item 5).
- **Steps:** reload the Backup folder; both info jobs run. SPYxFAMILY: expect title 1 "Contains
  titles 2+3+4+5+6+7+8+16+17", title 9 "Contains titles 10+39", no "play-all" text. Picard: expect
  title 3 "Contains titles 4+5+6".
- **Result:** PASSED 2026-11-27

### E-T2 — Cleanup changed nothing visible
- **Description:** removing PictureFit/RipPictureFit, the duplicated extras list and dead code
  changes nothing a user sees (item 10).
- **Steps:** start the app (settings.json still holds RipPictureFit). Expect: no "Settings
  Recovered" box. Remux, Input F:\remux_test, select The Blues Brothers (1980) {tmdb-525}. Expect:
  main title plus Deleted, Featurette, Scene, Trailer groups as before.
- **Result:** PASSED 2026-11-27

## Group F — Find first (code review 2026-11-27: item 4)

Records copied aside as `disc.json.before-groupF` (LEGEND OF DRUNKEN MASTER, LOGICAL_VOLUME_ID,
SPYxFAMILY_P1_D1) and put back when the group passes.

### F-T1 — Naming locked until Find
- **Description:** naming waits for Find; names given before Find-first don't count as found; a
  match saved before Find-first reads as a movie; Complete refuses while naming waits.
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER. Expect: the line "Find the disc first..." under
  the disc name; clicking a Name cell does nothing; Type dropdowns greyed; Apply off; "Not matched".
  Load Disc on STAR TREK PICARD S1 D1 (7 names, no match). Expect: the same line and lock, and
  Complete off. Load Disc on BLUES_BROTHERS_DOM. Expect: "Matched: The Blues Brothers (1980)
  (movie)" and no line (it is complete, so it stays locked and the button reads Edit, as before).
- **Result:** PASSED 2026-11-27

### F-T2 — Find a movie
- **Description:** Find lists movies and TV together, marked; picking a movie unlocks naming and
  saves Kind Movie; typing in the name locks it again.
- **Steps:** LEGEND OF DRUNKEN MASTER: type "Legend of Drunken Master" in the name box, Find.
  Expect: results marked Movie or TV on the right, the last line "No match: name it as a Movie / TV
  show". Pick the 1994 movie. Expect: "Matched: ... (movie)", the line gone, Name and Type usable.
  Set the longest title to Main title, Apply, Confirm. Expect: saved; disc.json has
  `"Kind": "Movie"`. Type one more letter in the name box. Expect: "Not matched", the line back,
  the list locked, Apply off. Delete the letter, Find, pick the movie again: unlocked.
- **Result:** PASSED 2026-11-27

### F-T3 — No match line
- **Description:** the No match line asks Movie or TV show, unlocks naming, and saves Kind with no
  match; Cancel on the question changes nothing.
- **Steps:** LOGICAL_VOLUME_ID: type "Zzq Test Movie", Find. Expect: the list opens with only (or
  ending in) the No match line. Pick it, then Cancel on the question. Expect: still "Not matched",
  still locked. Find again, pick No match, click Movie. Expect: "No match, named as a movie", the
  list unlocked. Set one title to Main title. Expect: its name shows "Zzq Test Movie". Apply,
  Confirm. Expect: disc.json has `"Kind": "Movie"` and `"Tmdb": null`.
- **Result:** PASSED 2026-11-27

### F-T4 — A TV pick is recorded as TV
- **Description:** picking a TV show records the disc as TV; naming stays locked until the TV build;
  Apply saves the match only; Complete stays off.
- **Steps:** SPYxFAMILY_P1_D1: type "Spy x Family", Find, pick the TV result. Expect: "Matched:
  SPY x FAMILY (2022) (TV show)", the line "This disc is a TV show. Naming episodes is not built
  yet.", the list still locked, Apply on. Apply, Confirm. Expect: "Saved the disc's name.";
  disc.json has `"Kind": "Tv"` and the show's TMDB id; Complete off.
- **Result:** PASSED 2026-11-27

## Group G — TV naming (2b-D)

Records copied aside as `disc.json.before-groupG` (SPYxFAMILY_P1_D1, STAR TREK PICARD S1 D1,
THE_CENTENNIAL, LOGICAL_VOLUME_ID) and put back when the group passes. Run order: G-T2, G-T3, G-T6, G-T7, G-T4, G-T5,
G-T8 (G-T4 rips what G-T2, G-T3 and G-T7 named). G-T2..G-T4 name SPYxFAMILY's short titles
(12-16, 5 s to 1:27) so G-T4's rip is quick; what they are named doesn't need to be what they hold.

### G-T1 — A show's episode list is read and saved
- **Description:** picking a show reads every season's episodes, Specials included, and Apply saves
  them with the match; Find again refreshes them (part 1).
- **Steps:** SPYxFAMILY_P1_D1: type "Spy x Family", Find, pick the TV result. Expect: the status line
  "Reading the episodes of SPY x FAMILY (2022) from TMDB", then "Matched SPY x FAMILY (2022) (TV
  show), N episodes in N seasons[, N specials]. Apply to save it." Apply, Confirm. Expect:
  disc.json's Episodes holds every season's episodes; Claude compares the counts with TMDB's seasons
  page. STAR TREK PICARD S1 D1: type "Star Trek Picard", Find, pick the show, Apply.
  Expect: 3 seasons' episodes saved; Complete still off.
- **Result:** PASSED 2026-11-27 (SPYxFAMILY 25/12/13 + 3 specials; Picard 10/10/10 + 44 specials,
  both saved. On the first Picard run the status line did not show the counts; a rerun showed
  them, and the cause was not found)

### G-T2 — Picking episodes
- **Description:** a TV disc offers Episode, Special and extras; the Name cell's list offers the
  show's episodes, narrows as typed, and drops one picked on another row (part 2).
- **Steps:** SPYxFAMILY_P1_D1 (matched in G-T1). Open title 12's Type. Expect: Episode, Special,
  then the extras types; no Main title or Edition. Choose Episode; the Name cell shows "Pick the
  episode", greyed. Click it. Expect: a list under it from "s01e01 - OPERATION STRIX" through
  season 3. Click "s01e01 - OPERATION STRIX". Expect: the cell shows it. Title 13: Episode, click
  the Name cell. Expect: the list starts at s01e02 and holds season 1 only (s01e01 is on title 12;
  one season per disc). Type "e03". Expect: the list narrows to s01e03 alone, ready; press Down
  once, Up once, Enter.
  Expect: "s01e03 - PREPARE FOR THE INTERVIEW". Apply, Confirm.
  Expect: saved; title 12 "SPY x FAMILY (2022) - s01e01 - OPERATION STRIX", title 13 "... -
  s01e03 - PREPARE FOR THE INTERVIEW" (Claude checks disc.json).
- **Result:** FAILED 2026-11-27: the list only flashed when the Name cell opened, and again each time
  the row was left and re-entered.
- **Remediation:** the list was opened as a WPF popup that closes on a click outside it, and the
  click that starts the edit counted as one. It now stays open by itself and closes when the edit
  ends or the Name box loses focus (back to the box reopens it).
- **Rerun result:** PASSED 2026-11-27

### G-T3 — Special, extra, typed episode
- **Description:** a Special picks from season 0; an extra and a typed (not picked) episode are
  saved, the typed one listed as a warning; text not in the s01e03 form is refused (part 2).
- **Steps:** SPYxFAMILY_P1_D1. Title 17: Episode, type "hello", Enter. Apply. Expect: Cannot
  Apply, title 17 "Pick the episode from the list, or type it as s01e03 - Title." OK. Load Disc on
  SPYxFAMILY again (drops that change). Title 14: Special, click the Name cell. Expect: three
  lines, s00e01..s00e03. Pick "s00e02 - Street Fighter 6 x Spy x Family Movie: Code: White".
  Title 21: Featurette, name "Test Extra" (title 21, not 15: 15 fails the info run's check and
  Complete would reject it). Title 16: Episode, type "s01e99 - Made Up Episode",
  Enter (the list empties for that text). Title 20: Episode, type "e17", Enter. Expect: "s01e17 -
  CARRY OUT THE GRIFFIN PLAN / FULLMETAL LADY / OMELET RICE ♥". Apply. Expect: the confirm lists "Typed, not picked from
  the show's TMDB episodes: title 16 s01e99 - Made Up Episode". Confirm. Expect: saved.
- **Result:** FAILED 2026-11-28 at step 1: Apply with "hello" on title 17 threw a
  NullReferenceException in TitleNaming.EpisodeFileName (episode was null) instead of Cannot Apply.
  Nothing was saved.
- **Remediation:** Apply's duplicate-name check (TitleNaming.Duplicates) built the file name of every
  row being saved, including rows Problem() had already refused; "hello" does not read as an
  episode, so there was no episode to build a name from. Duplicates now leaves out a row being saved
  that Problem() refuses (its problem is already listed). Applies to every row type.
- **Rerun result:** PASSED 2026-11-28

### G-T4 — Complete rips into show and season folders
- **Description:** episodes rip into `Show (Year) {tmdb-N}\Season NN\` under their episode names,
  the special into Season 00, the extra into the episodes' season (part 2).
- **Steps:** Output F:\remux_test. SPYxFAMILY_P1_D1: Complete. Expect: the confirm lists
  `F:\remux_test\SPY x FAMILY (2022) {tmdb-120089}\Season 00` and `...\Season 01`, and the typed
  episode warning. Confirm, let it finish. Expect in Season 01: "SPY x FAMILY (2022) - s01e01 -
  OPERATION STRIX.mkv", "... - s01e03 - PREPARE FOR THE INTERVIEW.mkv", "... - s01e99 - Made Up
  Episode.mkv", "... - s01e17 - CARRY OUT THE GRIFFIN PLAN - FULLMETAL LADY - OMELET RICE ♥.mkv",
  "Test Extra-featurette.mkv", plus G-T7's s01e02 and s01e50; in Season 00: "SPY x FAMILY (2022) - s00e02 - Street
  Fighter 6 x Spy x Family Movie - Code - White.mkv". (Claude checks the folders, then removes the
  rips; the ISO moves to Completed and is moved back.)
- **Result:** PASSED 2026-11-28 (the extra ripped as "test extra-featurette.mkv": typed in lower case in G-T3)

### G-T5 — TV disc with no match
- **Description:** No match as a TV show: no list, episodes typed, the show folder from the typed
  name; extras refused until an episode is named; three digits for episode 100 (part 2).
- **Steps:** LOGICAL_VOLUME_ID: type "Zzq Other Show", Find, No match, TV show. Title 1:
  Featurette, name "Bonus". Apply. Expect: Cannot Apply, "...a TV disc's extras go in its episodes'
  season folder. Name an episode first." OK. Title 2: Episode, click the Name cell. Expect: no list
  opens. Type "s01e100 - Hundred", Enter. Apply. Expect: the confirm lists it as typed. Confirm.
  Expect: title 2 "Zzq Other Show - s01e100 - Hundred" (Claude checks disc.json).
- **Result:** PASSED 2026-11-28

### G-T6 — Played opens the episode list; one season per disc
- **Description:** on a TV disc, closing the Played box for an unnamed title opens its Name cell
  with the episode list, nothing chosen; once an episode has a season, other Episode rows list only
  that season; a typed episode in another season is refused (Andy's review, 2026-11-27).
- **Steps:** SPYxFAMILY_P1_D1 (named in G-T2/G-T3). Load Disc; on the disc's menu go to the
  episode list and play episode 2 (not episode 1, whose start the Play All rule of part 3 settles).
  Expect: the Played box. OK. Expect: title 3 selected, its Type set to Episode, its Name cell
  editing with the list open, no line chosen; the list holds season 1 only, without s01e01,
  s01e03 and s01e17 (named in G-T2/G-T3). Press Esc. Load Disc again (drops that change). Title 17: Episode, type "s02e01 - Other
  Season", Enter. Apply. Expect: Cannot Apply, "A disc's episodes are all in one season, but these
  are not: season 1: titles 12, 13, 16, 20; season 2: titles 17." OK. Load Disc again.
- **Result:** FAILED 2026-11-28 at step 3: title 1 (the Play All, 2:49:33) opened with the episode
  list, not title 3. player.log: the disc plays episode 2 as Play All playlist 00008 from its
  second clip (play item 1, clip 00015); the player matched it to 00010 (title 3), but the Played
  box showed "Playlist 00008 -> title 1".
- **Remediation:** RipView.ShowPlayed used the player's matches only when there were two or more
  (an ambiguous start) and otherwise fell back to the playlist that played. It now uses the matches
  whenever a start was recorded, one or several; the playlist that played is used only when no
  start was recorded. A pick that started partway in on a clip with no playlist of its own says
  that no title matches it. Picks starting at the beginning of their own playlist are unchanged.
- **Rerun result:** PASSED 2026-11-28 (the step 6 message read as confusing; reworded as a
  follow-up, G-T9)

### G-T7 — Did you mean
- **Description:** typed episodes with a suggestion are offered in a Title Case style box: by
  season and number, else by title ignoring case and punctuation; ticked lines take the
  suggestion (Andy's review, 2026-11-27).
- **Steps:** SPYxFAMILY_P1_D1. Title 18: Episode, type "s01e02 - secure wife", Enter. Title 19:
  Episode, type "s01e50 - The Prestigious School's Interview!", Enter. Apply. Expect: a "Did You
  Mean" box, both ticked: title 18 "s01e02 - secure wife -> s01e02 - SECURE A WIFE", title 19
  "s01e50 - ... -> s01e04 - THE PRESTIGIOUS SCHOOL'S INTERVIEW". Untick title 19, Apply. Expect: the
  confirm lists title 19 as typed (and title 16 is not listed: it isn't being saved). Confirm.
  Expect: title 18 saved as s01e02 SECURE A WIFE, title 19 as typed (Claude checks disc.json).
- **Result:** PASSED 2026-11-28

### G-T8 — Names that don't fit a TV disc
- **Description:** a main title named while the disc was a movie, on a disc then found as a TV
  show, makes Apply ask "Clear names" or Cancel (Andy's review, 2026-11-27).
- **Steps:** THE_CENTENNIAL: type "Zzq Test Show", Find, No match, Movie. Title 1: Main title.
  Apply, Confirm. Then type one more letter in the name box and delete it, Find, No match, TV show.
  Title 2: Episode, type "s01e01 - Pilot", Enter. Apply. Expect: a box listing title 1 "Zzq Test
  Show", buttons Clear names and Cancel. Cancel. Expect: nothing saved. Apply again, Clear names,
  then Confirm. Expect: title 1's name and type are blank; title 2 "Zzq Test Show - s01e01 - Pilot"
  (Claude checks disc.json and naming.log's "name cleared" line).
- **Result:** FAILED 2026-11-28 at step 5: no Clear names box; Apply went straight to "Save 1
  name?" (answered No, nothing saved). Title 1's Type went blank the moment the disc became a TV
  show.
- **Remediation:** a TV disc's Type list has no Main title, so the dropdown, finding no match, set
  the row's Type to blank; MisfitNames judged the row by that blank Type and found nothing.
  MisfitNames now judges each title by the type it was saved with (NamingRow.AppliedType), so it no
  longer depends on what the dropdown shows. Covers movie -> TV and TV -> movie alike.
- **Rerun result:** PASSED 2026-11-28 (run from step 3; the disc was in the state step 2 leaves)

### G-T9 — Two-seasons message wording
- **Description:** the Cannot Apply line for episodes in more than one season lists each season on
  its own line, says "title" for one and "titles" for more, and ends with the rule (Andy,
  2026-11-28, from G-T6: the one-sentence form read as confusing).
- **Steps:** SPYxFAMILY_P1_D1, Load Disc. Title 17: Episode, type "s02e01 - Other Season", Enter.
  Apply. Expect: Cannot Apply reading
  "These episodes are from different seasons:" / blank line / "Season 1: titles 12, 13, 16, 20" /
  "Season 2: title 17" / blank line / "All the episodes on one disc must be from the same season."
  OK. Load Disc again (drops that change).
- **Result:** PASSED 2026-11-28

### G-T10 — Rip progress shows only the saving bar
- **Description:** each title's MakeMKV run first reopens the backup with a quick 0-100% bar of its
  own, then saves the title; the disc row shows "opening" with no percentage until MakeMKV starts
  saving (PRGT 5024), then "ripping N%" for the save only, so the percentage runs once per title
  (Andy, 2026-11-28, from G-T4: the percentage ran 0-100 twice per title).
- **Steps:** Output F:\remux_test. SPYxFAMILY_P1_D1: Load Disc, Complete, Confirm. Setup by Claude
  first: SPYxFAMILY's record copied aside as disc.json.before-gt10 and its ripped state cleared
  (Complete, FileName, FileBytes), so the eight titles named in G-T2..G-T7 rip again. Watch the disc row. Expect for each
  title: "(N/8) opening" with no percentage, then "(N/8) ripping" counting up from 0% once; never a
  percentage that runs to 100 and starts again. Claude removes the rips and moves the ISO back.
- **Result:** PASSED 2026-11-28 (first try showed Edit, not Complete: the app still held the record
  from before the setup, since records were read only on a Backup folder load; picking F:\rips again
  reread it. That led to G-T11)

### G-T11 — Load Disc rereads the disc's record
- **Description:** Load Disc reads the disc's disc.json again before listing its titles, so a change
  made outside the app since the Backup folder loaded is shown; not while a job runs on the disc
  (Andy, 2026-11-28, from G-T10's setup, which the app didn't see until F:\rips was picked again).
- **Steps:** rebuild, start the app, Rip mode, Backup F:\rips. SPYxFAMILY_P1_D1 is complete from
  G-T10, so Load Disc shows Edit; click Stop. Claude then clears its ripped state in disc.json
  outside the app (copy kept as disc.json.before-gt11). Without touching the Backup dropdown, click
  Load Disc on SPYxFAMILY. Expect: Apply (not Edit) and Complete enabled; the eight named titles
  have plain # cells, not green. Click Stop. Claude puts SPYxFAMILY's disc.json.before-groupG back.
- **Result:** PASSED 2026-11-28

### G-T12 — Play All rule on a TV disc
- **Description:** on a TV disc, an ambiguous Blu-ray start whose played playlist holds two or more
  other titles in full (a Play All) goes to the other candidate, and the Played box says why; movie
  discs keep the playlist that played (part 3; Andy, 2026-11-27). Nothing is saved: Find's match is
  dropped by Stop.
- **Steps:** SPYxFAMILY_P1_D1 (record as before group G: no match). Load Disc; type "Spy x Family",
  Find, pick the TV result (no Apply). On the disc's menu go to Episodes and play episode 1. Expect
  the Played box: "Ambiguous start:", "Playlist 00008 -> title 1 2:49:33", "Playlist 00009 ->
  title 2 0:24:11", and "Title 1 holds titles 2+3+4+5+6+7+8+16+17 in full (a Play All), so the pick
  goes to title 2." OK. Expect: title 2 selected, its Name cell open with the episode list. Esc.
  From the main menu choose Play All. Expect: the same Played box and title 2 (Play All is left
  unnamed; Andy, 2026-11-27). Esc. Stop.
  STAR TREK PICARD S1 D1: Load Disc; type "Star Trek Picard", Find, pick the show (no Apply). Play
  episode 1 from the disc's episode menu. Expect: an ambiguous start between playlists 00100
  (title 3) and 00101 (title 4), the line "Title 3 holds titles 4+5+6 in full (a Play All), so the
  pick goes to title 4.", and title 4 selected (named from an older test, so no list opens). Stop.
- **Result:** PASSED 2026-11-28. Correction to the Picard steps, from player.log and bd_debug.log:
  episode 1 from the episode menu plays its own playlist 00101 (one match, title 4, not ambiguous);
  the ambiguous start 00100/00101 came from Play All, and the rule sent it to title 4. On SPYxFAMILY
  both episode 1 and Play All play 00008 from the start (Known Issues).

## Group G part 4 — Remux/Transcode move into Completed\

Decisions: `Player_Integration_Plan.md`, group G part 4 (Andy, 2026-11-28). The move step is shared by
Remux and Transcode; these tests run it through Remux (no settings files, so each file is a
robocopy and quick). Every folder here is made by Rip, not by hand.
Setup (Claude): SPYxFAMILY_P1_D1 and THE_CENTENNIAL records copied aside as
`disc.json.before-groupG4`; `F:\rips\remux_out_test` created as the Remux Output. Between rips Claude
puts SPYxFAMILY's ISO back in ISO\ and its record back to the copy, so the disc can be ripped again
as "the next disc". Show folder below: `SPY x FAMILY (2022) {tmdb-120089}`, shortened to SPY.

### G-T13 — Only the season that ran moves
- **Description:** the move unit is the selected season folder, not the whole show: a season that
  wasn't ticked stays in Input (part 4, "only what was run").
- **Steps:** rebuild, start the app. Rip mode, Backup F:\rips, Output F:\remux_test. SPYxFAMILY:
  Load Disc; type "Spy x Family", Find, pick the TV show. Title 12: Episode, pick s01e01. Title 13:
  Episode, pick s01e02. Title 14: Special, pick s00e01. Apply, Confirm. Complete, Confirm, let it
  finish. Remux mode, Input F:\remux_test, Output F:\rips\remux_out_test, Run. Tick SPY > Season 01
  only. Start. Expect: no "Files Already in Completed" box; the log ends with "Moved: SPY\Season 01
  (2 files)"; the Season 01 row turns green; Season 00 stays uncoloured. Close. Claude checks:
  `F:\remux_test\Completed\SPY\Season 01` holds s01e01 and s01e02; `F:\remux_test\SPY` still holds
  Season 00 with s00e01.
- **Result:** PASSED 2026-11-28

### G-T14 — A later disc merges; only the files that ran move
- **Description:** a season folder already in Completed\ takes the next disc's files beside its own
  instead of the move being skipped; with Show Files on, only the ticked files move and the folder
  stays with the rest (part 4).
- **Steps:** Claude resets SPYxFAMILY (ISO back, record back). Rip mode, SPYxFAMILY: Load Disc;
  Find, pick the TV show. Title 13: Episode, pick s01e03. Title 16: Episode, pick s01e04. Apply,
  Confirm. Complete, Confirm, let it finish. Remux, Run, tick Show Files. Under SPY > Season 01 tick
  only the s01e03 file. Start. Expect: no clash box; "Moved: SPY\Season 01 (1 file)"; Season 01
  green. Close. Claude checks: Completed\SPY\Season 01 holds s01e01, s01e02, s01e03;
  `F:\remux_test\SPY\Season 01` still holds s01e04.
- **Result:** PASSED 2026-11-28

### G-T15 — Empty folders are removed after the last files move
- **Description:** a season folder emptied by the move is removed, and so is the show folder once
  its last season has gone (part 4).
- **Steps:** carry on from G-T14. Remux, Run (Show Files off). Tick SPY > Season 00 and Season 01.
  Start. Expect: "Moved: SPY\Season 00 (1 file)" and "Moved: SPY\Season 01 (1 file)", both rows
  green. Close. Claude checks: `F:\remux_test\SPY` is gone; Completed\SPY holds Season 00 (s00e01)
  and Season 01 (s01e01..s01e04).
- **Result:** PASSED 2026-11-28

### G-T16 — Clash, answered No
- **Description:** a file already in Completed\ under the same name is asked about once, at Start;
  No runs anyway and leaves the folder holding the clash in Input, logged and red (part 4,
  option A).
- **Steps:** Claude resets SPYxFAMILY. Rip mode, SPYxFAMILY: Load Disc; Find, pick the TV show.
  Title 12: Episode, pick s01e01. Apply, Confirm. Complete, Confirm, let it finish (disc 1 ripped
  again). Remux, Run, tick SPY > Season 01, Start. Expect: "Files Already in Completed" listing
  `SPY\Season 01\SPY x FAMILY (2022) - s01e01 - OPERATION STRIX.mkv`. No. Expect: the file is
  processed; the log reads "Move skipped (files already in Completed): SPY\Season 01"; Season 01
  red. Close. Claude checks: the file is still in `F:\remux_test\SPY\Season 01`; Completed\'s
  s01e01 unchanged (same modified time as after G-T13).
- **Result:** PASSED 2026-11-28

### G-T17 — Clash, answered Yes
- **Description:** Yes overwrites the file in Completed\ as the folder moves, with no second warning
  (part 4; Andy: "if a user says yes to an overwrite they know why").
- **Steps:** carry on from G-T16. Remux, Run, tick SPY > Season 01, Start. Expect: the same box. Yes.
  Expect: "Moved: SPY\Season 01 (1 file)", green. Close. Claude checks: `F:\remux_test\SPY` is gone;
  Completed\'s s01e01 now has G-T16's rip time; Season 01 still holds four episodes.
- **Result:** PASSED 2026-11-28

### G-T18 — A movie folder moves as before
- **Description:** a movie folder not yet in Completed\ moves there whole, as before part 4.
- **Steps:** Rip mode, THE_CENTENNIAL: Load Disc; type "Merge Test Movie", Find, "No match: name it
  as a Movie". Title 6: Featurette, name "Movie Extra". Apply, Confirm. Complete, Confirm, let it
  finish. Remux, Run, tick Merge Test Movie, Start. Expect: no clash box; "Moved: Merge Test Movie
  (1 file)"; the row green. Close. Claude checks: `F:\remux_test\Completed\Merge Test Movie\Movie
  Extra-featurette.mkv`; `F:\remux_test\Merge Test Movie` gone.
- **Result:** PASSED 2026-11-28

Cleanup when the group passes (Claude): records and ISOs put back, `F:\remux_test\Completed` and
`F:\rips\remux_out_test` removed.

## Group H — Run window output safety and settings records

Decisions: reference doc, "Run Window — Output Safety" and "Settings Records", and
`Player_Integration_Plan.md` group H (Andy, 2026-11-29). Setup (Claude): `F:\rips\remux_out_test`
and `F:\rips\transcode_out_test` created as Outputs. Remux tests use 1776's files in
F:\remux_test: Privy-deleted (162 MB) and Teaser-trailer (139 MB, no settings: robocopy), and
the Director's Cut (36 GB) for H-T3. Between tests Claude moves anything the run put in
`F:\remux_test\Completed\` back. Run order: H-T9, H-T1 .. H-T8, H-T10 .. H-T12.
Not tested: mkvmerge finishing with warnings (exit 1), and a file appearing in Output during the
run; neither can be made to happen on demand.

### H-T9 — Old .txt settings: Delete is the default
- **Description:** choosing an Input folder with old settings .txt files under Remux\ / Transcode\
  offers to delete them, Delete the default; Cancel leaves them and they are offered again.
- **Steps:** rebuild, start the app. Remux, Input F:\remux_test. Expect: "N old settings files
  (.txt) found. They are no longer used..." with Delete and Cancel, Delete highlighted (Claude
  counts the files beforehand). Cancel. Choose F:\remux_test again from the Input dropdown.
  Expect: the same box. Press Enter. Expect: the box closes. Claude checks: no .txt left under
  `F:\remux_test\Remux\` or `F:\remux_test\Transcode\`.
- **Result:** PASSED 2026-11-29

### H-T1 — Settings saved as JSON; run goes through Processing\
- **Description:** Save writes a JSON record (no Output needed); a run builds the command from it
  for the Run window's Output, writing into `Processing\` and moving the file into place.
- **Steps:** Remux, Input F:\remux_test, Output box left empty. Select 1776 (1972) {tmdb-14902},
  then Privy-deleted; tick its English audio track; Save Remux Settings. Expect: saved, the file
  green. Do the same for the Director's Cut file (for H-T3). Claude checks:
  `F:\remux_test\Remux\1776 (1972) {tmdb-14902}\Privy-deleted.json` holds the picks. Choose
  Output F:\rips\remux_out_test. Run, Show Files on, tick only Privy-deleted and Teaser-trailer,
  Start. Expect: no box; Privy's "Command:" has
  `--output "F:\rips\remux_out_test\Processing\1776 (1972) {tmdb-14902}\Privy-deleted.mkv"`, the
  next line "Output:  F:\rips\remux_out_test\1776 (1972) {tmdb-14902}\Privy-deleted.mkv";
  Teaser's robocopy copies into the same Processing folder; both green. Close. Claude checks:
  both files in `F:\rips\remux_out_test\1776 (1972) {tmdb-14902}\`; no Processing folder left.
- **Result:** PASSED 2026-11-29 (Privy was saved on a second pass; first pass saved only the Director's Cut)

### H-T2 — Overwrite box: Enter cancels, nothing runs
- **Description:** output files that already exist are listed at Start with Continue / Cancel;
  Cancel is the default, and Cancel runs nothing.
- **Steps:** Claude moves H-T1's two files back from Completed\. Run, Show Files on, tick
  Privy-deleted and Teaser-trailer, Start. Expect: "2 files already exist. Overwrite?" listing
  both paths under F:\rips\remux_out_test; Cancel highlighted. Press Enter. Expect: the box
  closes, the log stays empty, Start enabled.
- **Result:** FAILED 2026-11-29 at step 2: Continue had the blue accent and Cancel was grey, so the
  box looked as if Continue were the default (Andy: the accented button reads as the default, as
  in most applications). Enter did cancel: nothing ran. Andy also asked for the list without the
  full paths.
- **Remediation:** on Cancel-default boxes `ConfirmDialog` gives Cancel the accent and Continue
  the plain style (also Rip's two Complete confirms). The overwrite and Completed\ lists show each
  file by display name: movie or show with its year, then the extra's name, edition label or
  episode part ("1776 (1972) - Privy"). Andy first chose the path relative to Output, then this
  form after seeing it; the year is kept so remakes stay apart.
- **Changed steps:** step 2 expects "1776 (1972) - Privy" and "1776 (1972) - Teaser", and Cancel in
  the accent colour.
- **Rerun result:** PASSED 2026-11-29

### H-T3 — Continue, then Cancel mid-file: old output untouched
- **Description:** a cancelled file's staged output is deleted and the file already in Output is
  left as it was.
- **Steps:** Claude puts a small stand-in file under the Director's Cut name in
  `F:\rips\remux_out_test\1776 (1972) {tmdb-14902}\` and notes its size and time. Run, Show
  Files on, tick only the Director's Cut file, Start. Expect the box listing it. Continue. Once
  mkvmerge shows progress, Cancel. Expect: "Job cancelled..."; the row not moved. Close. Claude
  checks: stand-in unchanged; no Processing folder; the source still in F:\remux_test.
- **Result:** PASSED 2026-11-29 (cancelled at 2%; Andy: the closing "Job cancelled. Waiting for folder moves to complete…" says nothing about what happened, an old issue)

### H-T4 — Continue replaces; Completed\ box second, Enter = No
- **Description:** Continue replaces the existing output; the Completed\ box comes after the
  overwrite box and defaults to No.
- **Steps:** Claude leaves a Privy-deleted in `F:\remux_test\Completed\1776 (1972) {tmdb-14902}\`
  and puts a copy back in Input. Run, Show Files on, tick only Privy-deleted, Start. Expect: "1
  file already exists. Overwrite?" first. Continue. Expect: "Files Already in Completed" second,
  No highlighted. Press Enter. Expect: the file runs; "Move skipped (files already in
  Completed)"; the row red. Close. Claude checks: the Output copy has the new time; the Input copy
  is still in F:\remux_test.
- **Result:** PASSED 2026-11-29 (Andy read No as stop and the "Move skipped" line as unclear; both go to the queued messages review)

### H-T5 — Transcode Test Mode through Processing\
- **Description:** a Transcode run from defaults (no settings), in Test Mode, writes through
  `Processing\` under its `[test-nvenc]` name.
- **Steps:** Transcode, Input F:\remux_test, Output F:\rips\transcode_out_test, Run, Show Files
  on, tick only Kull the Conqueror (1997) {tmdb-17832}-480p, tick Test Mode, Start. Expect:
  "(No settings file found — running from defaults)"; the command's last path is under
  `F:\rips\transcode_out_test\Processing\` ending `-480p [test-nvenc].mkv`; "Output:" names it
  without `Processing\`. Let it finish. Close. Claude checks the file and that Processing\ is gone,
  then moves Kull back from Completed\.
- **Result:** PASSED 2026-11-29 (Andy: nothing on screen while ffmpeg skips to 10:00; raised as a Seeking message)

### H-T6 — View Command compares with the saved record
- **Description:** the "differ" warning compares the on-screen choices with the saved record.
- **Steps:** Remux, Input F:\remux_test, Output F:\rips\remux_out_test. Select 1776, then
  Privy-deleted (green). View Command. Expect: no "differ" warning; --output under
  F:\rips\remux_out_test. Close it. Tick one more audio track (don't save). View Command. Expect:
  the amber "The current selections differ from the saved settings file" warning. Select another
  file and back to Privy-deleted (drops the change).
- **Result:** PASSED 2026-11-29

### H-T7 — Processing\ hidden from the folder list
- **Description:** `Processing\` is in the global exclusion list.
- **Steps:** Claude makes an empty `F:\rips\remux_out_test\Processing\X`. Remux, Input
  F:\rips\remux_out_test. Expect: 1776 (1972) {tmdb-14902} listed, no Processing entry.
- **Result:** PASSED 2026-11-29

### H-T8 — Rip's job-start boxes default to Cancel
- **Description:** Enter answers No / Cancel on the boxes asked before a rip or backup starts.
- **Steps:** Rip mode, Backup F:\rips, Output F:\remux_test. THE_CENTENNIAL: Load Disc; type "Box
  Test", Find, "No match: name it as a Movie". Title 6: Featurette, name "Box Clip". Apply,
  Confirm. Complete. Expect: the rip confirm with Cancel highlighted. Press Enter. Expect: the box
  closes and nothing rips. If a disc with a backup in F:\rips is in a drive: Backup on that drive;
  expect "already exists. Overwrite?" with No highlighted; Enter; nothing is backed up. Claude
  puts THE_CENTENNIAL's record back afterwards.
- **Result:** PASSED 2026-11-29 (rip confirm only; the optional Backup step was not run)

### H-T10 — Saved for the other GPU: red, greyed, Show Files locked
- **Description:** a Transcode record saved for the other vendor shows red in the main window and
  can't be ticked in the Run window, where Show Files is switched on and locked; saving clears it.
- **Steps:** Transcode, Input F:\remux_test. Select Kull, its file, Save Transcode Settings.
  Claude then changes `"GpuVendor"` in its record to "Intel". Select another folder and back to
  Kull. Expect: the file red; hovering shows "Saved for Intel; Preferences is set to NVIDIA. Save
  the settings again to run it." Run (Show Files off). Expect: Show Files ticks itself and is
  greyed; Kull's file is red, greyed, can't be ticked, same tooltip; ticking Kull's folder leaves
  the file unticked. Close. Select the file, Save Transcode Settings (Yes to overwrite). Expect:
  green. Run. Expect: Show Files usable again.
- **Result:** PASSED 2026-11-29

### H-T11 — Record names a track the file doesn't have
- **Description:** on selection, missing tracks are listed and the file shows red; a run fails
  that file, logged.
- **Steps:** Claude adds audio stream 99 to Privy-deleted's Remux record. Remux, Input
  F:\remux_test, select 1776, then Privy-deleted. Expect: "Settings Don't Match" listing "audio
  track 99"; the file red, its tooltip saying the same. Output F:\rips\remux_out_test. Run, Show
  Files on, tick Privy-deleted (it is not greyed: only a probe can see this), Start, Continue if
  asked. Expect: the log line "The saved settings name tracks this file doesn't have: audio track
  99..."; the row red; nothing new in Output. Close. Claude puts the record back.
- **Result:** PASSED 2026-11-29 (correction to step 6: the row is not coloured. The Run window colours a row only through the move step, and a folder with a failed file never reaches it; queued as new behaviour)

### H-T12 — A run uses the record's own quality flags
- **Description:** the quality flags saved with a file are the ones its run uses, and a difference
  from Preferences shows the Warning column.
- **Steps:** Claude changes Kull's Transcode record `"QualityFlags"` to
  "-cq 20 -spatial-aq 1 -aq-strength 10". Transcode, Input F:\remux_test, select Kull's file.
  Expect: the Warning column "NVENC Quality Flags differ from App Settings". Output
  F:\rips\transcode_out_test. Run, Show Files on, tick Kull's file, tick Test Mode, Start,
  Continue if asked. Expect: the command holds "-cq 20". Let it finish. Close. Claude moves Kull
  back and removes its record.
- **Result:** PASSED 2026-11-29 (run slow with BDO in the foreground)

## Group I — Ripping phase (Andy's order, 2026-11-30)

Decisions: `Player_Integration_Plan.md`, "Player freeze on disc switch" (Andy, 2026-11-30).

### I-T1 — Closing the app with a disc loaded
- **Description:** closing the app with a disc loaded first stops VLC off the UI thread, the way a
  disc switch does, then disposes the player and closes, so the exit can't freeze on VLC's video
  window (option A, Andy 2026-11-30).
- **Steps:** rebuild, start the app. Rip mode, Backup F:\rips. 1) Load Disc on BLUES_BROTHERS_DOM
  (Blu-ray), let it play, close the app with the X. Expect: the app closes within a second or two,
  no hang. 2) Start the app, Load Disc on THE_CENTENNIAL (DVD), let it play, File → Exit. Expect:
  the same. 3) Start the app, Load Disc on BLUES_BROTHERS_DOM, click Stop and at once close the app
  with the X. Expect: the same. 4) Start the app, stay in Remux mode, close it. Expect: closes as
  before. Claude checks afterwards: no new entry in `%LocalAppData%\TranscodeTools\crash.log`.
- **Result:** PASSED 2026-11-30

Setup for I-T2..I-T5 (Claude): SPYxFAMILY_P1_D1 and LOGICAL_VOLUME_ID records copied aside as
`disc.json.before-groupI` and put back when the group passes; Output F:\remux_test.

### I-T2 — Season asked on Find; episodes bound to it
- **Description:** picking a TV show on Find asks which season the disc holds, Specials last; Cancel
  takes nothing; the episode list offers only that season; an episode typed outside it is refused
  (Andy, 2026-11-30, item 12b).
- **Steps:** rebuild, start the app. Rip mode, Backup F:\rips. SPYxFAMILY_P1_D1: Load Disc; type
  "Spy x Family", Find, pick the TV result. Expect: a Season box "Which season of SPY x FAMILY (2022)
  is on this disc?" listing Season 01, Season 02, Season 03, Specials (Season 00), Season 01
  selected. Cancel. Expect: still "Not matched", naming locked. Find again, pick the TV result,
  Season 01, OK. Expect: "Matched: SPY x FAMILY (2022) (TV show), Season 1", naming open. Title 12:
  Episode, click the Name cell. Expect: the list holds season 1 only (s01e01..s01e25). Pick s01e01.
  Title 21: Featurette, name "Season Extra". Title 17: Episode, type "s02e01 - Other Season", Enter.
  Apply. Expect: Cannot Apply, "This disc is set to Season 1, but these episodes are not:" /
  "title 17  s02e01 - Other Season" / "All the episodes on one disc must be from its season. Find
  the show again to change the season." OK. Click title 17's Name cell, clear the text, pick
  s01e02 from the list. Apply, Confirm. Expect: saved; disc.json has `"Season": 1` (Claude checks),
  naming.log's disc line ends ", Season 1".
- **Result:** PASSED 2026-11-30 (run with titles 3 and 17 as s01e02 and s01e03, then Complete: the
  episodes and "Season Extra-featurette.mkv" ripped into `Season 01\`, the extra into the disc's season)

### I-T3 — Specials disc: specials and extras only
- **Description:** a disc set to Specials takes specials and extras with no episode named, and its
  extras rip into Season 00 (before: "Name an episode first").
- **Steps:** carry on from I-T2. Claude resets SPYxFAMILY's record to the before-groupI copy. Load
  Disc; type "Spy x Family", Find, pick the TV result, Specials (Season 00), OK. Expect: "...,
  Specials". Title 12: Episode, click the Name cell. Expect: no list opens. Set title 12's Type to
  Special, click the Name cell. Expect: s00e01..s00e03. Pick s00e01. Title 21: Featurette, name
  "Bonus Extra". Apply, Confirm. Expect: saved, no refusal. Complete, Confirm, let it finish.
  Claude checks: `F:\remux_test\SPY x FAMILY (2022) {tmdb-120089}\Season 00\` holds the s00e01
  file and "Bonus Extra-featurette.mkv"; then removes the rips and moves the ISO back.
- **Result:** PASSED 2026-11-30 (saved and ripped with the extra alone, title 13, into `Season 00\`)

### I-T4 — No match TV disc: season typed
- **Description:** No match as a TV show asks for the season number; extras can then be named with
  no episode, into that season's folder.
- **Steps:** LOGICAL_VOLUME_ID: Load Disc; type "Zzq Season Show", Find, No match, TV show. Expect: a
  Season box with "Season number (0 for Specials):" and a text box. Type "x", OK. Expect: the box
  stays open (Andy, 2026-11-30, first run: it must also say why - now a box "Invalid entry, use
  numerals only.", OK returns to the number box; at most four digits can be typed). Type "2", OK. Expect: "No match, named as a TV show, Season 2". Title 1: Featurette,
  name "Bonus". Title 2: Episode, type "s01e01 - Pilot", Enter. Apply. Expect: Cannot Apply, title 2
  not in Season 2. OK. Change title 2 to "s02e01 - Pilot", Enter. Apply, Confirm. Expect: saved
  (Claude checks disc.json: `"Season": 2`).
- **Result:** PASSED 2026-11-30 (on the rerun with the "Invalid entry" box; run on titles 28 and 29)

### I-T5 — Disc saved before the season was asked
- **Description:** a TV disc saved before this change takes its season from its named episodes.
- **Steps:** Claude takes I-T2's saved SPYxFAMILY record and removes its `Season` line. Load Disc on
  SPYxFAMILY. Expect: "Matched: SPY x FAMILY (2022) (TV show), Season 1", naming open, Complete
  enabled. Stop.
- **Result:** PASSED 2026-11-30

Cleanup (Claude, 2026-11-30): both records put back from `disc.json.before-groupI` (checksums match
the originals), the backups and the SPY x FAMILY rips in F:\remux_test removed, ISOs in ISO\.

### I-T6 — DVD title contents from the IFO cells
- **Description:** a DVD's info run records each title's contents from its title set's cells,
  leaving out 0-second cells, shown in the tooltip and info.log (Andy, 2026-11-30, item 12c).
  Expected values measured beforehand from the discs' own IFOs.
- **Steps:** Claude renames THE_CENTENNIAL's and SB30NNW1's records to `disc.json.before-IT6` (no
  names on either) so their info runs again. Rebuild, start the app. Rip mode, Backup F:\rips.
  Expect: both info jobs run and finish. THE_CENTENNIAL: Load Disc, hover title 3. Expect: "Contains
  titles 1+2"; titles 1, 2, 4, 5, 6 show no contents line. SB30NNW1: Load Disc, hover title 43.
  Expect: "Contains titles 45+53+54". Hover title 47. Expect: "Contains titles 55+57". Hover title
  48. Expect: "Contains titles 56+58". Stop. Claude checks each info.log for the matching "title N
  contains titles ..." lines (also 49, 50 and 52, copies MakeMKV skipped, which have no row).
- **Result:** PASSED 2026-11-30 (the first info runs were made by a build from before the change and
  recorded no contents; their records were set aside and the rebuilt app ran them again. Also run
  on LOONEY_TUNES_GOLDEN_DISC_1: title 1, 1:43:35, contains titles 2-15 (the 14 cartoons, whose
  runtimes sum to 1:43:35 exactly) and 21-22)

## Group J — Discs ripped at once (Andy, 2026-12-01)

A disc rips its titles one at a time; "Titles ripped at once" and RipMonitor (rip_perf.csv) are
removed. Preferences → Rip → Discs ripped at once (default 1) limits how many discs' Complete rip
together; one over the limit reads Queued and starts by itself, in click order, when a disc ahead of
it finishes; Cancel takes a queued disc out of line.

Setup (Claude, before each of J-T2..J-T4): BLUES_BROTHERS_DOM and 1SCORPION_KING_2KULL_CONQUEROR
records copied to `disc.json.before-groupJ`, then reopened (not complete) with Blues Brothers titles
15 and 16 and Scorpion King titles 6 and 12 unripped; their earlier rips moved out of the Output so
no overwrite box appears. Backup `F:\rips`, Output `F:\remux_test`. Blues Brothers' two titles take
about 1:45 together, long enough for the steps.

### J-T1 — Preferences: Discs ripped at once
- **Description:** the Rip tab has Discs ripped at once (default 1) in place of Titles ripped at
  once; a settings.json still holding the old setting loads with no recovery message.
- **Steps:** Rebuild, start the app. Expect: no "settings.json could not be read" message.
  Preferences → Rip. Expect: "Discs ripped at once:" with 1, its hint below; no "Titles ripped at
  once". Type 3, Cancel; open Preferences again. Expect: 1. Close.
- **Result:** PASSED 2026-12-01

### J-T2 — Second disc queued, then rips by itself
- **Description:** at the limit, a second Complete is queued and starts on its own when the first
  disc finishes; each disc rips one title at a time.
- **Steps:** Discs ripped at once = 1. Rip mode, Backup F:\rips, Output F:\remux_test. Load Disc on
  BLUES_BROTHERS_DOM, Complete, Confirm. Expect: its row "(1/2) opening", then "(1/2) ripping N%".
  Load Disc on 1SCORPION_KING_2KULL_CONQUEROR, Complete, Confirm. Expect: its row reads "Queued", its
  button reads Cancel, its title list locked. Wait. Expect: Blues Brothers goes on to "(2/2)" (never
  two titles at once) and finishes with its message; then Scorpion King starts by itself, "(1/2)
  opening", and finishes with its message. Claude checks: both discs' rip.log have no "At once" line
  and their log folders no rip_perf.csv; the four files are in their movie folders; no Ripping\ left.
- **Result:** PASSED 2026-12-01 (Blues Brothers 12:24:26, Scorpion King started 12:26:07 after it;
  no new rip_perf.csv, the old ones in those log folders are from 11-27)

### J-T3 — Cancel a queued disc
- **Description:** Cancel on a queued disc takes it out of line with nothing ripped; the disc ahead
  carries on.
- **Steps:** Claude resets both discs. Discs ripped at once = 1. Blues Brothers Complete, Confirm;
  Scorpion King Complete, Confirm. Expect: Scorpion King "Queued". Click its Cancel. Expect: its row
  "Taken out of queue", the status line "1SCORPION_KING_2KULL_CONQUEROR was taken out of the queue. Nothing
  was ripped.", no message box; Blues Brothers still ripping. Let Blues Brothers finish. Expect:
  Scorpion King does not start. Load Disc on Scorpion King. Expect: titles 6 and 12 unripped (no
  green), Complete enabled. Stop.
- **Result:** FAILED 2026-12-01 (first run): the row read "Ready", not "Cancelled." - a finished row
  showed its message only while running or failed, so the step was wrong; the status line message
  wasn't seen (Andy: it is too far from the list to notice). Everything else as expected.
- **Remediation:** a row keeps its last result until the disc is next used ("Taken out of queue"),
  since the row is where you look (Andy, 2026-12-01). Step changed to expect it.
- **Rerun result:** PASSED 2026-12-01

### J-T4 — Raising the limit starts a queued disc
- **Description:** a limit raised in Preferences starts discs already queued, without waiting for
  the disc ahead to finish.
- **Steps:** Claude resets both discs. Discs ripped at once = 1. Blues Brothers Rip Disc, Confirm;
  Scorpion King Rip Disc, Confirm. Expect: Scorpion King "Queued". Preferences → Rip: Discs ripped
  at once = 2, OK. Expect: Scorpion King starts at once ("(1/2) opening") while Blues Brothers is
  still ripping; both finish. Set Discs ripped at once back to 1. Claude puts both records back from
  `disc.json.before-groupJ` and the earlier rips back in place.
- **Result:** PASSED 2026-12-01

Added 2026-12-01 (Andy, after J-T3): the Complete button is now Rip Disc (its boxes and messages
too); a disc in the player reads "Active", not "Playing"; Rip Disc clears the title list as Stop
does (clicking the row lists it again, locked). J-T4..J-T7 below use the new names.

Added 2026-12-01 (Andy, after J-T2): Complete's message boxes removed (success and cancel behind
`ShowCompleteMessages` in code, failures replaced by the red row with View log); the Tracks column
removed and the lists' columns filling their width. J-T3 and J-T4 run on this build: where they
finish a disc, expect the status line and no box.

### J-T5 — Disc list layout
- **Description:** no Tracks column; no empty strip after the Load Disc or Backup buttons; Disc
  wide enough for 1SCORPION_KING_2KULL_CONQUEROR; Status (disc list) and Disc (drive list) take
  the width the other columns leave.
- **Steps:** Rebuild, start, Rip mode. Expect: disc list columns Disc | Status | button, the
  button against the list's right edge; 1SCORPION_KING_2KULL_CONQUEROR shown whole. Drive list:
  Backup against its right edge. Widen and narrow the window, and drag the splitter between the two
  lists. Expect: Status (and the drive list's Disc) grow and shrink with it, the buttons stay at the
  right edge, no sideways scroll bar. Drag the Disc column's header edge narrower. Expect: Status
  widens to keep the button at the edge.
- **Result:** PASSED 2026-12-01 (the full-name check after Claude put the two discs' ISOs back in ISO\)

### J-T6 — Complete ends with no message box
- **Description:** a finished or cancelled Complete reports on the status line only.
- **Steps:** Covered by J-T3/J-T4's finished discs (status line "<DISC> complete, 2 titles ripped. ISO was
  moved to Completed.", no box). Then: Claude resets Blues Brothers. Rip Disc, Confirm; while title 15 rips,
  its row's Cancel. Expect: row "Cancelled: 0 of 2 ripped", status line "The rip of BLUES_BROTHERS_DOM was
  cancelled. 0 of 2 titles ripped.", no box.
- **Result:** PASSED 2026-12-01

### J-T7 — Failed title: red row and View log
- **Description:** a title Rip Disc rejects turns the row red with View log, which opens rip.log
  at the reason; no box.
- **Steps:** Claude resets Blues Brothers with titles 15 and 16 marked ripped, so Complete rips
  only what is named next. Load Disc on BLUES_BROTHERS_DOM; title 27 (0:00:59, a clip played only
  inside longer playlists, which Rip Disc can't check): Featurette, name "Clip Test". Apply,
  Confirm. Rip Disc, Confirm. Expect: the row red, Status "0 of 1 ripped, 1 failed" with View log at
  the right; the status line says it is not complete; no box. Click View log. Expect: rip.log opens,
  its last run has "title 27: REJECTED: it failed the info run's check: built from clip ...". Claude
  restores the record from `disc.json.before-groupJ`.
- **Result:** PASSED 2026-12-01 (record restored from disc.json.before-groupJ after)

### J-T8 — List headers don't highlight
- **Description:** a list header no longer lights up on hover or click (Andy, 2026-12-01, from J-T3:
  the old WinForms ListView could turn that off; WPF can't without a template, so the header got a
  full template from Aero2 minus its highlight). App-wide.
- **Steps:** Rip mode: hover over and click each header in the drive list and the disc list.
  Expect: no colour change. Drag a column edge. Expect: the column resizes as before, divider line
  unchanged. Remux mode: select a file, then do the same on the track lists' headers (audio,
  subtitles). Expect: the same.
- **Result:** PASSED 2026-12-01

### J-T9 — Moving ISO shown before the disc leaves
- **Description:** after a rip with the ISO move on, the row reads "Moving ISO to Completed" for at
  least 5 seconds before the disc leaves the list (Andy, 2026-12-01: on a fast drive the disc just
  vanished).
- **Steps:** Claude resets Scorpion King. Load Disc on 1SCORPION_KING_2KULL_CONQUEROR, Rip Disc,
  Confirm. Expect: after "(2/2) ripping", the row reads "Moving ISO to Completed" for about 5
  seconds, then leaves the list; the status line "1SCORPION_KING_2KULL_CONQUEROR complete, 2 titles
  ripped. ISO was moved to Completed."
- **Result:** PASSED 2026-12-01

Cleanup (Claude, 2026-12-01): both records put back from `disc.json.before-groupJ` (identical by
cmp) and the backups removed; both ISOs in ISO\; the Group J rips in F:\remux_test removed and
Scorpion King's earlier rip renamed back; no Ripping\ left.

## Group K — Rip mode's message boxes in the app's look (Andy, 2026-12-01)

Every box Rip mode shows uses the app's look (ripping phase item 4). OK boxes are MessageDialog: the
message and one accented OK. Yes/No questions are ConfirmDialog, the button named for what it does
(Clear, Overwrite, Back up again, Save, Replace); those asked before a job runs or overwrites keep
Cancel as the default, in the accent colour. Both are laid out by ThemedDialog. Built first with no
icon (Andy: start with no icon and see); after K-T1 (Andy: "it does look weird without icons")
each OK box has Windows' own icon (the one it had as a MessageBox: information, warning or error),
every ConfirmDialog question has the question mark, and every window's title bar follows the dark
theme, app-wide (DarkTitleBar). Remux, Transcode and Preferences boxes are not part of this group.

Setup (Claude, done 2026-12-01): BLUES_BROTHERS_DOM's record copied to
`disc.json.before-groupK`, then reopened (not complete) with title 40 (Theatrical-trailer) unripped;
its file is still in `F:\remux_test\The Blues Brothers (1980) {tmdb-525}\`. Backup `F:\rips`,
Output `F:\remux_test`.

### K-T1 — OK boxes in the app's look
- **Description:** the player's boxes are MessageDialog: app colours, no icon, one accented OK that
  Enter and Esc both close.
- **Steps:** Rebuild, start the app, Rip mode, Backup F:\rips, Output F:\remux_test. Load Disc on
  BLUES_BROTHERS_DOM. Click the player (green border), then click it again. Expect: "The player only
  takes the keyboard..." in the app's look, title Player, no icon, OK accented. Press Enter. Expect:
  it closes. In the player, pick any menu item with the arrows and Enter. Expect: the Played box in
  the same look. Press Esc. Expect: it closes. Stop.
- **Result:** PASSED 2026-12-01. Andy then asked for icons ("it does look weird without icons")

### K-T2 — OK box over another dialog (Season)
- **Description:** the Season picker's "Invalid entry" is MessageDialog, centred on the Season box,
  and closing it goes back to that box.
- **Steps:** Load Disc on THE_CENTENNIAL. Find. Pick "No match: name it as a Movie / TV show", then
  TV show. In the season box type `a`, OK. Expect: "Invalid entry, use numerals only." in the app's
  look, title Season, the yellow warning icon, centred on the season box. OK. Expect: back in the season box with
  `a` selected. Cancel. Expect: the disc is not matched ("Not matched"). Stop.
- **Result:** PASSED 2026-12-01

### K-T3 — Question with a named button
- **Description:** Clear Backup History asks in ConfirmDialog with Cancel and Clear, Clear the
  default (accented); Esc answers Cancel.
- **Steps:** Rip mode, File → Clear Backup History. Expect: "Clear the backup directory history?" with
  the question-mark icon, buttons Cancel and Clear, Clear accented. Press Esc. Expect: the box closes; the Backup dropdown
  still lists F:\rips.
- **Result:** PASSED 2026-12-01

### K-T4 — Apply asks Save
- **Description:** Apply's confirm names its button Save; Cancel saves nothing.
- **Steps:** Load Disc on BLUES_BROTHERS_DOM. In title 39's Name cell add ` 2` to the end, Enter.
  Apply. Expect: "Save 1 name?" with the question-mark icon, buttons Cancel and Save, Save accented. Cancel. Expect: nothing
  saved (status line unchanged, the name still shows its edit). Stop, then Load Disc on
  BLUES_BROTHERS_DOM again. Expect: title 39's name as it was, no ` 2`. Stop.
- **Result:** PASSED 2026-12-01
- **Note:** Claude's setup for this group had the same FileBytes null error found in group L, so the app rebuilt BLUES_BROTHERS_DOM's record at 19:50 (log folder 20261201_195058); Andy set the disc up himself in the app to run the test, so the result stands.

### K-T5 — Overwrite question, Cancel the default
- **Description:** Rip Disc's "Files already exist" is ConfirmDialog with Cancel and Overwrite,
  Cancel the default and accented; Enter rips nothing.
- **Steps:** Load Disc on BLUES_BROTHERS_DOM. Rip Disc. Expect: "Files already exist. Overwrite?" with
  the question-mark icon, buttons Cancel and Overwrite, Cancel accented. Press Enter. Expect: the box closes, nothing rips
  (no Rip Disc confirm, the row not ripping), the trailer file in F:\remux_test untouched. Stop.
  Claude puts the record back from `disc.json.before-groupK` and checks the trailer file's date.
- **Result:** PASSED 2026-12-01 (record restored; trailer still dated 2026-11-27, no Ripping\ folder)
- **Note:** Claude's setup for this group had the same FileBytes null error found in group L, so the app rebuilt BLUES_BROTHERS_DOM's record at 19:50 (log folder 20261201_195058); Andy set the disc up himself in the app to run the test, so the result stands.

### K-T6 — Icons and dark title bars
- **Description:** OK boxes carry Windows' own icon and every window's title bar follows the
  Windows theme, app-wide, including when the theme changes while the app is open.
- **Steps:** Windows in dark mode. Rebuild, start the app. Expect: the main window's title bar is
  dark. Rip mode: Load Disc on BLUES_BROTHERS_DOM, click the player twice. Expect: the Player box
  with the blue information icon and a dark title bar. OK. Stop. Open Preferences. Expect: dark title
  bar. Cancel. Remux mode, choose any Input folder with files, open the Run window. Expect: dark
  title bar. Close it. Leave the app open and switch Windows to light mode (Settings →
  Personalization → Colors → Choose your mode: Light). Expect: the main window's title bar turns
  light with the app's colours. Switch Windows back to dark. Expect: it turns dark again.
- **Result:** PASSED 2026-12-01 (Andy: "it looks excellent")

## Group L — Rip Disc's overwrite box (Andy, 2026-12-01)

When target files already exist, Rip Disc first shows an overwrite box listing them the way Remux
and Transcode's box does (display names, at most 20, then "...and N more"; FileListing), buttons
Cancel and Continue, Cancel the default; then its usual confirm. Built first as one box holding
both (item 5's "asks twice"); Andy found it too busy (L-T1 first look) and chose two boxes, the
overwrite first. The change from before item 5: the overwrite box lists the files and reads
Continue. The listing moved out of RunRemux into FileListing.cs so all the boxes share it; Remux and
Transcode's boxes are unchanged.

Setup (Claude, 2026-12-01, redone 20:55): the first setup set an unripped title's FileBytes to
null; FileBytes is a number that can't be null, so the app couldn't read either record, treated
both discs as having none and ran a fresh info run at 20:48 that replaced them (Rip Disc
unavailable). Both restored from `disc.json.before-groupL` and set up again with FileBytes 0, then
loaded with the app's own DiscRecord class before handing over. 1SCORPION_KING_2KULL_CONQUEROR
(Multiple Titles) reopened with titles 6 (The Scorpion King, whose file is in the Output) and 12
(Kull, whose target is not: only a -480p copy) unripped. BLUES_BROTHERS_DOM reopened with title 15
(the main title, whose target is not in the Output: only a -1080p copy) unripped. Backup
`F:\rips`, Output `F:\remux_test`. Restart the app before L-T1.

### L-T1 — Overwrite box first, Cancel rips nothing
- **Description:** with files to overwrite, Rip Disc first shows a box listing them, buttons Cancel
  and Continue, Cancel the default; Cancel stops there.
- **Steps:** Rebuild, start the app, Rip mode, Backup F:\rips, Output F:\remux_test. Load Disc on
  1SCORPION_KING_2KULL_CONQUEROR. Rip Disc. Expect: a box with the question-mark icon reading "1
  file already exists. Overwrite?" and "The Scorpion King (2002)", nothing else; buttons Cancel
  and Continue, Cancel accented. Press Enter. Expect: the box closes, no other box opens, nothing
  rips. Stop.
- **Result:** PASSED 2026-12-01 (first look at the one-box version: "This is so busy"; rebuilt as two boxes, then passed)

### L-T2 — Continue, then the rip confirm
- **Description:** Continue leads to the usual Rip Disc confirm; Confirm rips, the existing file
  is replaced, the new one written, and the disc marked complete.
- **Steps:** Load Disc on 1SCORPION_KING_2KULL_CONQUEROR. Rip Disc. Click Continue. Expect: the Rip
  Disc confirm, "Rip 2 titles into: F:\remux_test\The Scorpion King (2002) {tmdb-9334},
  F:\remux_test\Kull the Conqueror (1997) {tmdb-17832} and mark 1SCORPION_KING_2KULL_CONQUEROR
  complete? Its ISO will be moved to Completed.", buttons Cancel and Confirm. Click Confirm.
  Expect: the row rips "(1/2)" then "(2/2)" and finishes; the status line
  "1SCORPION_KING_2KULL_CONQUEROR complete, 2 titles ripped. ISO was moved to Completed."; after
  about 5 s the disc leaves the list. Claude checks both files in F:\remux_test have today's date
  and no Ripping\ is left, then moves the ISO back from Completed\, removes the new Kull rip and
  puts the record back from `disc.json.before-groupL`.
- **Result:** PASSED 2026-12-01 (both files dated 21:08, no Ripping\ left; ISO moved back, record restored, the new Kull rip removed)

### L-T3 — Nothing to overwrite: Confirm
- **Description:** with no files to overwrite the box has no overwrite lines and its button reads
  Confirm.
- **Steps:** Load Disc on BLUES_BROTHERS_DOM. Rip Disc. Expect: one box with the question-mark icon
  reading "Rip 1 title into: F:\remux_test\The Blues Brothers (1980) {tmdb-525} and mark
  BLUES_BROTHERS_DOM complete? Its ISO will be moved to Completed.", no "already exist" line;
  buttons Cancel and Confirm, Cancel accented. Cancel. Expect: nothing rips. Stop. Claude puts the
  record back from `disc.json.before-groupL`.
- **Result:** PASSED 2026-12-01 (record restored)

### L-T4 — Remux's overwrite box unchanged
- **Description:** the Run window's overwrite box lists files as before, now through FileListing.
- **Steps:** Remux mode, Input F:\remux_test, Output F:\rips\remux_out_test. Run. Tick
  "1776 (1972) {tmdb-14902}". Start. Expect: "3 files already exist. Overwrite?" listing "1776
  (1972) - Director's Cut", "1776 (1972) - Privy", "1776 (1972) - Teaser"; buttons Cancel and
  Continue, Cancel accented. Cancel. Expect: nothing runs. Close.
- **Result:** PASSED 2026-12-01

## Group M — Ripping's shared log handler and the portable app (Step 5, Andy 2026-12-04)

Rip logs move to one folder per disc, `<Backup>\Logs\<DISC>\`, one file per kind (backup,
info, naming, player, rip; with Rip Verbose Logging also bd_debug and vlc), only ever added to,
each session starting with a `==== <Kind> <date time> ====` line. One background writer (RipLog)
writes them; nothing is written on the UI thread. Write Log Files off: nothing is written for Rip,
as for Remux/Transcode. Verbose adds MakeMKV's raw lines (SINFO/TINFO/CINFO/DRV/PRGC/PRGT/TCOUNT),
the player's Debug lines, bd_debug.log and vlc.log. Show Output (disc row right-click, and the new
Window menu in Rip mode) shows a disc's job output, live, until the disc is next used. View log
opens the disc's log folder, as Remux's View Log does; a red row with logging off shows Show
Output instead. settings.json, crash.log and bd_debug.log live beside the exe. Help -> User Guide
opens the wiki. Plan: Step 5 in Player_Integration_Plan.md.

Setup (Claude, before the tests): THE_CENTENNIAL's and STAR TREK PICARD S1 D1's records copied to
`disc.json.before-groupM`; Claude renames THE_CENTENNIAL's record aside where a test says so.

### M-T8 — First start: settings beside the exe, at defaults
- **Description:** settings.json is read from the exe's folder; the old one in AppData is not read,
  so the first start is at defaults and asks for the tool paths (no conversion, Andy).
- **Steps:** Build and run the Debug build. Expect: "Please set all tool paths before continuing."
  then Preferences opens with empty tool paths. Cancel, then close the app. Claude checks
  `bin\Debug\net10.0-windows\` and copies your old `%AppData%\TranscodeTools\settings.json` there
  (test setup only, so the other tests have your paths and token). Run again. Expect: no prompt,
  your paths in Preferences.
- **Result:** PASSED 2026-12-04 (Preferences was filled in and saved on the first start: it wrote
  settings.json beside the exe at defaults, AppData untouched; the old one was copied over it)

### M-T9 — A folder the app can't write to
- **Description:** the app checks it can write beside itself at start-up, and says so and closes
  rather than failing to save every setting.
- **Steps:** Copy the `bin\Debug\net10.0-windows` folder into `C:\Program Files\` (Explorer asks for
  admin; allow it). Run `TranscodeTools.exe` from the copy (not as admin). Expect: "Can't Write to the
  App's Folder", naming the folder, and the app closes. Delete the copy.
- **Result:** PASSED 2026-12-04 (the folder's contents were copied into Program Files rather than
  the folder itself; the expected message showed and the app closed)

### M-T1 — Info run: one log per disc, raw lines dropped, Show Output live
- **Description:** the info run writes `Logs\<DISC>\info.log` with a session header; MakeMKV's raw
  lines are left out without verbose; Show Output follows the run live.
- **Steps:** Preferences -> Logging: Write Log Files on, Rip Verbose Logging off. Claude renames
  THE_CENTENNIAL's disc.json aside. Rip mode, Backup Directory F:\rips. Expect: THE_CENTENNIAL's
  row runs its info run. While it runs, right-click its row -> Show Output. Expect: the menu reads
  Show Output, View Log, Open Folder in Explorer, Cancel; a window "Output - THE_CENTENNIAL" adding
  lines as MakeMKV prints them. When the row reads Ready, Claude checks
  `F:\rips\Logs\THE_CENTENNIAL\info.log`: starts "==== Info", then "Disc: THE_CENTENNIAL", MSG
  lines, the title contents lines; no SINFO/TINFO/CINFO/DRV lines.
- **Result:** PASSED 2026-12-04 (info.log: one "==== Info" session, 25 lines, MSG lines and the
  title contents, no raw lines). Andy: the output window needs a Close button; added 2026-12-04,
  checked in M-T6.

### M-T6 — Window menu, rolling output, the note
- **Description:** the Window menu (Rip mode only) lists discs with output this session; the output
  rolls, each job under its header (Andy, 2026-12-04: Load Disc no longer clears it); the window has
  a Close button; a disc with nothing this session shows a note; View Log with no logs says why.
- **Steps:** Rebuild. Claude moves THE_CENTENNIAL's disc.json aside so its info run reruns on
  start. Run, Rip mode, F:\rips. When THE_CENTENNIAL reads Ready, right-click -> Show Output.
  Expect: the first line "==== Info <date time> ====", then the info run's lines; a Close button at
  the bottom right. Click Close. Window menu. Expect: "Output - THE_CENTENNIAL" (and no other disc).
  Click it; leave the window open. Load Disc on THE_CENTENNIAL. Expect: the info lines stay, and
  "==== Player <date time> ====" then "opened F:\rips\ISO\..." are added below. Press Esc in the
  window. Expect: it closes. Right-click STAR TREK PICARD S1 D1 -> Show Output. Expect: "Nothing has
  run for STAR TREK PICARD S1 D1 in this session. Output is kept only while the app is open. If
  logging is enabled, earlier runs are in its logs: right-click the disc → View Log." Close it.
  Right-click it -> View Log. Expect: a box "No logs were found for STAR TREK PICARD S1 D1. Logging
  was not enabled when this disc was processed, or its logs have been deleted." Switch to Remux
  mode. Expect: no Window menu. Back to Rip mode.
- **Result:** PASSED 2026-12-04. Andy then asked for the note and View Log to check for
  existing logs (four note endings; a warning box when opening logs with logging off), to be built
  after M-T6b; the note step is re-run then.

### M-T6b — Complete ends the disc's output
- **Description:** marking a disc complete adds the Complete step to its output and starts a new,
  empty one; an open window keeps the old one until closed (Andy, 2026-12-04).
- **Steps:** (Follows M-T6.) Load Disc on THE_CENTENNIAL; name its shortest title (any name) and
  Apply. Window menu -> Output - THE_CENTENNIAL; leave it open. Rip Disc; confirm (and Mark
  complete). Expect: "==== Rip <date time> ====" and the rip's lines added below the earlier ones;
  when it finishes, "==== Complete <date time> ====", "ISO moved: ...", "marked complete"; the row
  leaves the list and the window still shows everything. Window menu. Expect: no THE_CENTENNIAL.
  Close the window. Claude puts THE_CENTENNIAL back: the ISO to ISO\, the record from
  disc.json.before-groupM, the ripped file aside.
- **Result:** PASSED 2026-12-04 (put back: ISO to ISO\, record from disc.json.before-groupM, the
  post-test record kept as disc.json.after-MT6b; the test rip's `F:\remux_test\Centennial (1978)
  {tmdb-5608}\` folder, holding only it, deleted)

### M-T6c — The note and View Log check for logs
- **Description:** the note for a disc with nothing this session says whether it has logs, and with
  logging off that no new ones are written; View Log with logs and logging off warns first, then
  opens the folder (Andy, 2026-12-04).
- **Steps:** Rebuild; run, Rip mode, F:\rips, Write Log Files on. Right-click THE_CENTENNIAL -> Show
  Output. Expect the note ending "Earlier runs are in its logs: right-click the disc → View Log."
  Close. Right-click STAR TREK PICARD S1 D1 -> Show Output. Expect it ending "No logs were found for
  this disc." Close. Preferences -> Logging: Write Log Files off; OK. THE_CENTENNIAL -> Show Output.
  Expect "...View Log. Logging is currently disabled, no new logs will be written." Close.
  THE_CENTENNIAL -> View Log. Expect the box "Logging is currently disabled, no new logs will be
  written."; OK; then Explorer opens `F:\rips\Logs\THE_CENTENNIAL`. PICARD -> Show Output. Expect
  "...No logs were found for this disc. Logging is currently disabled, no new logs will be
  written." Close. PICARD -> View Log. Expect the box "Logging is not enabled, so no logs will be
  written for STAR TREK PICARD S1 D1. Turn on Write Log Files in Preferences → Logging." Preferences:
  Write Log Files back on.
- **Result:** PASSED 2026-12-04 (no log files changed while Write Log Files was off)

### M-T1b — Player and naming logs
- **Description:** player.log and naming.log go to the disc's folder, each session with its header;
  without verbose the player's Debug lines are left out.
- **Steps:** With THE_CENTENNIAL loaded, play a title from the menu until the Played box shows.
  OK. Stop. Claude checks `Logs\THE_CENTENNIAL\player.log`: "==== Player", "opened", Info lines,
  "Played:", "closed"; no "Debug" lines.
- **Result:** PASSED 2026-12-04 (the session's "closed" line is written at Stop; checked after it)

### M-T3 — A failed rip with logging on: View log
- **Description:** a red row's link reads View log and opens the disc's log folder; rip.log and
  naming.log are there.
- **Steps:** Output Directory F:\remux_test. Load Disc on STAR TREK PICARD S1 D1. Find "Star Trek
  Picard", pick the TV show, Season 1, Apply (Save). Rip Disc; confirm. Expect: title 11 (not
  checkable) is rejected; the row turns red, "0 of 1 ripped, 1 failed", with View log at the right.
  Click View log. Expect: Explorer at `F:\rips\Logs\STAR TREK PICARD S1 D1\` holding naming.log,
  player.log and rip.log. Right-click the row -> View Log. Expect: the same folder. Claude checks
  rip.log: "==== Rip", "title 11: REJECTED".
- **Result:** PASSED 2026-12-07

### M-T3b — A failed rip with logging off: Show Output, nothing written
- **Description:** with Write Log Files off nothing is written for Rip; the red row's link reads
  Show Output; View Log warns that logging is off, then opens the logs M-T3 wrote.
- **Steps:** Preferences -> Logging: Write Log Files off. Expect: Rip Verbose Logging greyed. OK.
  Rip Disc on STAR TREK PICARD S1 D1 again; confirm. Expect: red row, link "Show Output". Click it.
  Expect: the output window with "REJECTED" for title 11, long lines wrapped (Andy, 2026-12-07). Right-click the row -> View Log. Expect: a
  box "Logging is currently disabled, no new logs will be written." (M-T3 left logs), then Explorer
  opens the disc's log folder. Claude checks rip.log did not grow. Preferences: Write
  Log Files back on.
- **Result:** PASSED 2026-12-07 (rip.log unchanged, one Rip session). The first try showed
  M-T3's output then a Load Disc session, since the Rip Disc step was missed; redone. Wrapping not
  seen: the app was not rebuilt after the change; checked in M-T4.

### M-T4 — Verbose: raw lines in info.log
- **Description:** with Rip Verbose Logging on, info.log also keeps MakeMKV's raw lines.
- **Steps:** Preferences -> Logging: Write Log Files on, Rip Verbose Logging on. Claude renames
  THE_CENTENNIAL's disc.json aside again. Pick F:\rips again in Backup Directory. Expect: the info
  run runs. Claude checks info.log has a second "==== Info" session holding TINFO and SINFO lines.
- **Result:** PASSED 2026-12-07 (the new session, the 4th in info.log, is 351 lines with 72 TINFO,
  231 SINFO and 6 CINFO lines; the earlier ones without verbose are 25 lines each). Output window
  wraps long lines (the change from M-T3b, now built). Record put back: the run's copy kept as
  disc.json.after-MT4.

### M-T5 — Verbose: player Debug lines, bd_debug.log and vlc.log
- **Description:** verbose adds the player's Debug lines and the disc's own bd_debug.log and
  vlc.log; the app-folder bd_debug.log is still cleared at start-up.
- **Steps:** (verbose still on) Load Disc on BLUES_BROTHERS_DOM. Press a few arrow keys, play
  something until the Played box. OK. Stop. Claude checks `Logs\BLUES_BROTHERS_DOM\`: player.log's
  new session has "Debug" lines (navigate, title ->); vlc.log starts "==== VLC"; bd_debug.log starts
  "==== libbluray" with libbluray's lines; and `bd_debug.log` beside the exe exists.
- **Result:** PASSED 2026-12-07 (player.log 54 Debug lines among 176, ending "closed"; vlc.log
  2,115 lines from "==== VLC"; bd_debug.log 1,142 lines from "==== libbluray", the disc's part of
  the working file beside the exe, which exists)

### M-T2 — Backup: backup.log and "processed before"
- **Description:** a backup writes `Logs\<DISC>\backup.log`; with its ISO gone, its record still
  makes "processed before" be asked.
- **Steps:** Needs a disc in the drive (any you have to hand). Write Log Files on. Backup. Expect:
  the backup runs and the disc's row appears and runs its info run. Claude checks
  `Logs\<DISC>\backup.log` ("==== Backup", "Disc:", "Backup complete"), then moves the new ISO
  aside. Backup again. Expect: "<DISC> has been processed before. Back it up again?" Cancel. Claude
  moves the ISO back.
- **Result:** PASSED 2026-12-07 (LOONEY_TUNES_GOLDEN_DISC_2, E:: backup.log one "==== Backup" session
  ending "Backup complete"; the ISO moved back to ISO\)

### M-T2b — "Processed before" with logging off
- **Description:** "processed before" is judged from the backup in Completed\ or the disc's record,
  not the logs, so it is asked with Write Log Files off (Andy, 2026-12-04).
- **Steps:** 1776 in E: (ISO in Completed\, record in Rip\1776\). Preferences -> Logging: Write Log
  Files off. Claude moves `Logs\1776\` aside. Backup on E:. Expect: "1776 has been processed
  before. Back it up again?" Cancel. Claude moves 1776's disc.json aside (Completed\ ISO alone).
  Backup on E:. Expect: the same question; Cancel. Claude puts the record back and moves the
  Completed\ ISO aside (record alone). Backup on E:. Expect: the same question; Cancel. Claude
  puts the ISO and logs back. Write Log Files back on.
- **Result:** PASSED 2026-12-07 (all three rounds asked; 1776 had no log folder, so none was
  moved; no Logs\1776\ written; ISO and record put back)

### M-T10 — Remux logs unchanged
- **Description:** Remux and Transcode still log to `<Output>\Logs\<timestamp>\<folder>\`.
- **Steps:** Remux mode, Input F:\remux_test, Output F:\rips\remux_out_test. Run, tick one folder,
  Start (Continue if asked to overwrite). Expect: it runs as before. Claude checks a new
  `F:\rips\remux_out_test\Logs\<timestamp>\<folder>\<file>.log`.
- **Result:** PASSED 2026-12-07 (Logs\20261207_123858\The Scorpion King (2002) {tmdb-9334}\ holds its .log,
  header, command and Completed line as before; the folder moved to Completed\ and was put back)

### M-T11 — Help -> User Guide
- **Description:** opens the wiki (Andy, 2026-12-04).
- **Steps:** Help -> User Guide. Expect: the browser opens github.com/asheimo/Transcode-Tools/wiki.
- **Result:** PASSED 2026-12-07

### M-T12 — Preferences: Cancel undoes the move box too
- **Description:** ticking "Disable automatic move of completed folders" used to save every setting
  at once, so Cancel afterwards left the changes in settings.json. The box now saves only with the
  rest, on OK (Andy, 2026-12-07: fix it before testing).
- **Steps:** Preferences -> Logging: change Folder History Size (e.g. 6 to 9). File Management tab: tick
  "Disable automatic move of completed folders". Cancel. Close the app and start it again.
  Expect: Preferences shows the old history size and the box unticked.
- **Result:** PASSED 2026-12-07 (settings.json still 6 and the box off)

## Group N — Matches record their source (ripping item 7 part 1, Andy 2026-12-08)

Part 1 of TheTVDB as a second source: nothing changes on screen. The match a disc (or a Multiple
Titles main title) holds is now `Match` in disc.json, with its source (`"Source": "Tmdb"` or
`"Tvdb"`), in place of `Tmdb`; the folder tag comes from the source ({tmdb-N} / {tvdb-N}). Records
saved before (SchemaVersion 1) are converted as they are read: "Tmdb" becomes "Match", marked TMDB
(Andy: converted, not dropped); the file changes at its next save, as SchemaVersion 2. naming.log's
disc line names the source ("TMDB The Blues Brothers (1980) id 525") and reads "no match" with
none (was "no TMDB match"). Plan: ripping item 7 in Player_Integration_Plan.md.

Setup (Claude, done): BLUES_BROTHERS_DOM's, 1SCORPION_KING_2KULL_CONQUEROR's, STAR TREK PICARD S1
D1's and LEGEND OF DRUNKEN MASTER's records copied to `disc.json.before-groupN`.

### N-T1 — Old records keep their match
- **Description:** schema 1 records load with their TMDB match, on the disc and on a Multiple
  Titles disc's main titles; names and folders read as before.
- **Steps:** Build and run. Rip mode, Backup Directory F:\rips. Load Disc on BLUES_BROTHERS_DOM.
  Expect: "Matched: The Blues Brothers (1980) (movie)", the main title's name greyed as "The Blues
  Brothers (1980) {tmdb-525}". Load Disc on STAR TREK PICARD S1 D1. Expect: "Matched: Star Trek:
  Picard (2020) (TV show), Season 1", its seven names as before. Load Disc on
  1SCORPION_KING_2KULL_CONQUEROR and click each main title row (6 and 12). Expect: each shows its own
  "Matched: ..." line.
- **Result:** PASSED 2026-12-08

### N-T2 — A save writes the new shape
- **Description:** a converted record is saved as schema 2, the match as "Match" with its source,
  on the disc and on each main title.
- **Steps:** (Follows N-T1.) On BLUES_BROTHERS_DOM click Edit; on 1SCORPION_KING_2KULL_CONQUEROR click
  Edit. Claude checks both disc.json files. Expect: "SchemaVersion": 2; "Match" with "Source":
  "Tmdb" (Blues Brothers on the disc, Scorpion King on titles 6 and 12); no "Tmdb" left. Claude then
  puts both records back from `disc.json.before-groupN`.
- **Result:** FAILED 2026-12-08: the new shape was right ("SchemaVersion": 2, "Match" with "Source":
  "Tmdb" on Blues Brothers and on Scorpion King's titles 6 and 12, no "Tmdb" key), but each match
  also saved "SourceLabel" and "Tag", which are worked out from the source and are not part of the
  record.
- **Remediation:** `[JsonIgnore]` on MediaMatch.SourceLabel and MediaMatch.Tag (DiscRecord.cs). Both
  records put back from `disc.json.before-groupN`. Container build: 0 errors, 0 warnings.
- **Changed steps:** the same, after rebuilding; Expect adds: no "SourceLabel" or "Tag" in either file.
- **Rerun result:** PASSED 2026-12-08

### N-T3 — A new match is saved with its source
- **Description:** Find and Apply on a disc with no match save the match with "Source": "Tmdb",
  and naming.log's disc line names the source.
- **Steps:** Write Log Files on. Load Disc on LEGEND OF DRUNKEN MASTER, type "Legend of Drunken
  Master" in the name box, Find, pick the movie, Apply (Save). Expect: the main title greyed as
  "... {tmdb-N}". Claude checks disc.json ("Match" with "Source": "Tmdb", SchemaVersion 2) and
  `Logs\LEGEND OF DRUNKEN MASTER\naming.log` (the disc line reads "TMDB ... id N"), then puts the
  record back.
- **Result:** PASSED 2026-12-08 (disc.json: SchemaVersion 2, "Match" TMDB 12207, no SourceLabel/Tag;
  title 2 "The Legend of Drunken Master (1994) {tmdb-12207}"; naming.log "TMDB The Legend of Drunken
  Master (1994) id 12207, movie". Record put back; the run's copy kept as disc.json.after-NT3)

## Group O — Starting on the disc row (Andy, 2026-12-08)

Load Disc's row reads Starting, drawn at the click, until VLC is playing the disc and has listed
its titles, then Active; the first load of Java can hold the window for a while, and the row now
says something is happening. The button reads Stop while Starting.

### O-T1 — Starting through the first Java load
- **Description:** the row shows Starting from the click until the disc plays, then Active.
- **Steps:** Close the app if it is open, then start it (Java has not loaded yet). Rip mode, Backup
  Directory F:\rips. Load Disc on LEGEND OF DRUNKEN MASTER. Expect: the row reads Starting at once
  and its button Stop; Starting stays through the wait; Active once the disc's picture shows. Stop.
  Load Disc on THE_CENTENNIAL (DVD). Expect: Starting briefly, then Active.
- **Result:** PASSED 2026-12-08

### O-T2 — Stop while Starting
- **Description:** Stop during Starting stops the disc and leaves the row Ready.
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER and click Stop as soon as the row reads Starting
  (if the window is held, click as soon as it answers). Expect: the row reads Ready, the title list
  clears, the player panel shows "Click Load Disc on a disc to play it." and nothing goes on playing.
- **Result:** PASSED 2026-12-08

## Group P — The player's M and S keys (Andy, 2026-12-08)

M (the disc's top menu, `DiscPlayer.TopMenu`) and S (skip the playing Blu-ray playlist to 1 s
before its end, `SkipPlaylist`) are mapped again in the Rip view's player; they came across in
Step 1 with no key. Not mentioned to users; at publish they go behind a command-line switch.

### P-T1 — M and S on Drunken Master's start-up run
- **Description:** S skips a start-up playlist the app leaves to play; M goes to the menu when the
  disc allows it (11-13: blocked during 00005, accepted during 00011).
- **Steps:** Rip mode, F:\rips. Load Disc on LEGEND OF DRUNKEN MASTER, choose English. When 00005
  plays (the warning), press M. Expect: nothing changes (the disc blocks it). Press S. Expect: 00005
  ends and the next playlist starts. During 00011 press M. Expect: the disc's main menu. Claude
  checks player.log for "top menu", "menu call blocked by the disc" and "skip: playlist ...".
- **Result:** PASSED 2026-12-08 (two runs. 1: M at the end of 00005 blocked; M during 00011 accepted,
  menu 00000 ~14 s after Enter. 2: S skipped 00005; M as 00011 began blocked; S skipped 00011; M during
  00013 accepted, menu ~12 s after Enter)

### P-T2 — Start-up asking after Enter: Drunken Master
- **Description:** the start-up asking carries on after an Enter while non-content plays, so Drunken
  Master's language choice no longer stops it; the disc takes the call during 00011 (as the probe
  measured 11-12) and 00013 never plays.
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER, choose English, press nothing else. Expect: the
  main menu within about 15 s of the Enter; 00013 (the 6-minute trailers) doesn't play. Claude checks
  player.log for "asking only while non-content plays" and "menu call accepted".
- **Result:** PASSED 2026-12-08 (call blocked at 00005, accepted as 00011 started; menu 00000 16 s after
  the Enter; 00013 never played)

### P-T3 — Picks unaffected: Blues Brothers
- **Description:** a pick still plays and is matched when the asking carries on after Enter; the
  movie's four start-up playlists block the call, and asking ends at the movie (content).
- **Steps:** Load Disc on BLUES_BROTHERS_DOM, let it reach the menu, pick the movie, press nothing.
  Expect: the bumpers play, then the movie is picked and skipped, the Played box shows 00800, the menu
  returns. Then pick extra 00300. Expect: Played box 00300. Claude checks player.log: calls at 00050,
  00053, 00055, 00011 each "blocked", then "00800 after Enter is content ... no more asking".
- **Result:** PASSED 2026-12-08 (four calls blocked, asking ended at 00800, movie and 00300 picked and
  matched as before)

### P-T4 — Start-up skip: Blues Brothers' movie pick
- **Description:** after an Enter, a non-content playlist that blocks the menu call is skipped; a
  push back by the disc is skipped again (at most 2 tries); the pick itself is never skipped by it.
- **Steps:** Write Log Files and Rip Verbose Logging on. Load Disc on BLUES_BROTHERS_DOM, let it reach
  the menu, pick the movie, press nothing. Expect: the bumpers before the movie go by in a few
  seconds each instead of ~26 s in all; the movie is picked and skipped, Played box 00800, menu back.
  Claude checks player.log for "start-up: skipping playlist 00050 ..." (and "went back" if the disc
  pushes back) and bd_debug.log.
- **Result:** FAILED 2026-12-08: the skips worked (Enter to movie 21 s, was 54 s at P-T3; 00011 3.5 s
  instead of 23 s) but each next playlist's opening was read as a push back: libbluray resets PSR7
  to 0 before logging the next "Title ... selected", so "went back to play item 0" was logged and a
  second skip sent as 00053, 00055 and 00011 opened. bd_debug.log: 00050 was not pushed back this
  time (End of title after the first skip); on 00055 the disc itself sought back to the start three
  times (bdj SEEK,0), a real push back, and the app's skips on 00053/00055 never reached libbluray (no
  SEEK logged for them). After the movie, the key press on 00012 was S (logged "skip: playlist
  00012"), and it skipped.
- **Remediation:** BdLogReader raises PlaylistEnded on libbluray's "End of title" / "close playlist";
  BluRayPicks stops watching the skipped playlist there. Container build: 0 errors, 0 warnings.
- **Changed steps:** the same, after rebuilding; Expect adds: no "went back to play item 0" at a
  playlist change.
- **Rerun result:** PASSED 2026-12-08

### P-T5 — Start-up skip: Drunken Master
- **Description:** the warning 00005 after the language Enter is skipped; the menu call during 00011
  is accepted as before.
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER, choose English, press nothing. Expect: the warning
  goes by in about a second, the main menu within a few seconds; 00013 doesn't play.
- **Result:** FAILED 2026-12-08: menu 5.8 s after the Enter (was 16 s), 00013 didn't play; but 00011's
  opening was read as 00005 pushing back and a second skip was sent (same cause as P-T4).
- **Remediation:** BdLogReader raises PlaylistEnded on libbluray's "End of title" / "close playlist";
  BluRayPicks stops watching the skipped playlist there. Container build: 0 errors, 0 warnings.
- **Changed steps:** the same, after rebuilding; Expect adds: no "went back to play item 0" at a
  playlist change.
- **Rerun result:** PASSED 2026-12-08

### P-T6 — Start-up skip: Picard unchanged
- **Description:** on a disc with nothing non-content between Enter and the pick, nothing is skipped.
- **Steps:** Load Disc on STAR TREK PICARD S1 D1, let it reach the menu (00006 still plays in full:
  before any Enter), pick episode 1, press nothing. Expect: as in the 13:40 run; no "start-up:
  skipping" line in player.log.
- **Result:** PASSED 2026-12-08

### P-T7 — After the pick: Blues Brothers' bumper 00012
- **Description:** after a pick comes back, a non-content playlist that isn't the menu picked from
  and has no menu graphics is skipped; the menu itself is left alone.
- **Steps:** Load Disc on BLUES_BROTHERS_DOM, reach the menu, pick the movie, press nothing. Expect:
  after the Played box, 00012 goes by in a second or two, then the menu. Pick extra 00300. Expect:
  back to the menu as before. Claude checks player.log ("after the pick: skipping playlist 00012",
  "00020 is the menu the pick was made from").
- **Result:** PASSED 2026-12-08 (00012 3 s, was 15 s; 00020 left)

### P-T8 — After the pick: Picard's menu left alone
- **Description:** Picard comes back on 00010, not the 00009 it was picked from; its menu graphics
  keep it from being skipped.
- **Steps:** Load Disc on STAR TREK PICARD S1 D1, reach the menu, pick episode 1, press nothing.
  Expect: back on the menu and it stays there. Claude checks for "00010 has menu graphics".
- **Result:** PASSED 2026-12-08 ("00010 has menu graphics, left to play")

### P-T9 — After the pick: Drunken Master unchanged
- **Description:** Drunken Master comes back to the menu it was picked from; nothing skipped.
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER, choose English, pick the movie from the menu.
  Expect: back on the menu, nothing skipped ("00000 is the menu the pick was made from").
- **Result:** PASSED 2026-12-08 ("00000 is the menu the pick was made from")

### P-T10 — Before the first Enter: Picard's start-up
- **Description:** a non-content playlist with no menu graphics before any Enter is skipped (00006);
  the menu, with menu graphics, is left alone.
- **Steps:** Load Disc on STAR TREK PICARD S1 D1, press nothing. Expect: the 29 s of logos go by in a
  second or two, then the main menu, which stays. Then pick episode 1. Expect: as before.
- **Result:** PASSED 2026-12-08 (00006 skipped, ~1 s; 00009 and 00010 left, menu graphics). Re-run
  with P-T11's fix, since it changes shared code: PASSED 2026-12-08

### P-T11 — Before the first Enter: Blues Brothers' menu seen to loop
- **Description:** BB's first playlist is its Java menu (no menu graphics): skipped once, seen to
  loop when the disc selects it again, then left alone.
- **Steps:** Load Disc on BLUES_BROTHERS_DOM, press nothing for 20 s. Expect: the menu's intro is cut
  short, the menu shows and stays (no endless reloading). Pick the movie. Expect: as in P-T7, and
  after it "00020 is the menu the pick was made from". Claude checks player.log for "playlist 00020
  loops after its end".
- **Result:** FAILED 2026-12-08: on screen as expected (00020 skipped once, "loops after its end
  (selected again)", menu stayed; movie pick, 00012 skipped, 00020 left), but 00012 was also logged as
  a loop the moment it was skipped. libbluray logs "close playlist" while opening a playlist (00012:
  selected, close, selected again); the loop check started on that close and took the second
  selection for a loop. Here harmless (00012 was already skipped), but 00012 would not have been
  skipped after a later pick.
- **Remediation:** BdLogReader tells "End of title" (played to its end) from "close playlist";
  only End of title starts the loop check. Container build: 0 errors, 0 warnings.
- **Changed steps:** the same, after rebuilding; Expect adds: no "00012 loops" line.
- **Rerun result:** PASSED 2026-12-08 (00020 seen to loop; 00012 skipped, not taken as a loop)

### P-T12 — Before the first Enter: Drunken Master unchanged
- **Description:** the language screen (menu graphics) is left alone; the rest is as P-T5.
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER, wait 10 s on the language screen, then choose
  English. Expect: the language screen waits for you; then as P-T5.
- **Result:** PASSED 2026-12-08 (00002 "has menu graphics, left to play"; menu 6 s after the Enter).
  Re-run with P-T11's fix: PASSED 2026-12-08

## Group Q — TheTVDB as a source (ripping item 7 part 2, Andy 2026-12-08)

Find's sources are TMDB and TheTVDB, set in Preferences → Rip → Lookup sources (each with an Active
box, its key, Up/Down for the order). Find searches the first active one; its list offers "Search
<next source>". A show's episodes come from the source it was picked from; a movie's folder tag is
always {tmdb-N} (a TheTVDB movie's from its record), a show's its source's. The match line names the
source and when it was read. The About box and Find's list carry the sources' credits (TMDB logo and
notice, TheTVDB link). Plan: ripping item 7 in Player_Integration_Plan.md; Reference doc: Rip Mode —
Lookup Sources.

Setup (Claude, before the tests): `settings.json` beside the Debug exe copied to
`settings.json.before-groupQ`; the records of LOONEY_TUNES_GOLDEN_DISC_1, BLUES_BROTHERS_DOM,
1SCORPION_KING_2KULL_CONQUEROR and LEGEND OF DRUNKEN MASTER copied to `disc.json.before-groupQ`. Your
TheTVDB key is in `F:\rips\tvdb_key.txt`.

### Q-T1 — Old settings keep the TMDB token
- **Description:** a settings.json saved before part 2 (TmdbReadAccessToken) is converted as it is
  read: the token becomes the TMDB row, ticked; TheTVDB is listed with no key.
- **Steps:** Build and run. Preferences → Rip. Expect: Lookup sources lists TMDB (ticked, "Key set")
  then TheTVDB (unticked and greyed, "No key"); with TMDB selected the key box holds your token and
  the hint names the TMDB API Read Access Token. OK. Claude checks settings.json. Expect:
  "LookupSources" with "Source": "Tmdb" first, no "TmdbReadAccessToken".
- **Result:** PASSED 2026-12-08 (TMDB first and Active with the old token, no TmdbReadAccessToken).
  Andy: the key should take effect with a button rather than as it is typed. Built the same day:
  Set, which checks the key with the site first (Andy's choice); Q-T2 rewritten for it

### Q-T2 — Sources box: keys in the rows, Set checks, Remove, order, Cancel
- **Description:** each row holds its key. With none, the row has a box to paste into and Set, which
  asks the site and says in a popup whether it accepted the key; only an accepted key is kept, shown
  masked (four groups, last four characters clear) with Remove in place of Set. Remove clears the key
  and unticks the source. Up/Down, left of the list, move the highlighted row and grey out at the
  ends. The highlighted row's hint is under the list. Text left in a row's box without Set isn't
  saved. Cancel undoes it all, OK keeps it.
- **Setup:** Claude puts settings.json back from `settings.json.before-groupQ` (app closed): TMDB
  with your token, TheTVDB with no key.
- **Steps:**
  1. Preferences → Rip. Expect: Up/Down left of the list. TMDB first, ticked, "•••• •••• •••• " and
     the last four characters of your token, with Remove. TheTVDB with an empty box and Set, its tick
     box greyed. TMDB highlighted: Up greyed, Down not; TMDB's hint under the list.
  2. Click in TheTVDB's box. Expect: TheTVDB highlighted, its hint under the list, Up not greyed,
     Down greyed.
  3. Type "wrong", Enter. Expect: a popup "TheTVDB refused the key, so it was not set."; "wrong"
     still in the box.
  4. Replace it with the key from `F:\rips\tvdb_key.txt`, click Set. Expect: a popup "TheTVDB
     accepted the key. Tick TheTVDB to use it."; the row masked with Remove. Tick it.
  5. Click Up. Expect: TheTVDB first, Up greyed.
  6. TheTVDB's Remove. Expect: empty box and Set, unticked and greyed. Cancel, reopen Preferences →
     Rip. Expect: as at step 1.
  7. TheTVDB: paste the key, Set, tick it, Up. TMDB's Remove, paste the TheTVDB key into TMDB's box,
     Set. Expect: "TMDB refused the key, so it was not set." Leave it in the box and click OK.
     Reopen Preferences → Rip. Expect: TheTVDB first, ticked, masked; TMDB with an empty box and
     Set, unticked.
  Claude checks settings.json after step 7. Expect: TheTVDB first, Active, with the key; TMDB with
  no key and not Active. Claude then puts the TMDB token back (app closed).
- **Result:** FAILED 2026-12-08: settings.json had TheTVDB first and Active with its key, but the TMDB
  row held the TheTVDB key (36 characters) in place of the TMDB token. A key left in the box is kept
  unchecked on OK or a selection change, including one Set had just refused
  Fixed the same day: only Set changes a key; what is left in a box without it is dropped. Then the
  box redesigned (Andy): keys in the rows, masked, Set/Remove per row, popup result, Up/Down on the
  left. Steps above rewritten for it. During the rerun (Andy): Up/Down centred beside the list;
  they didn't update after a move (the list keeps the moved row selected, so SelectionChanged
  doesn't fire), fixed; the selected row greyed when the list lost focus (Aero2's ListBoxItem),
  now one colour as the app's other tables (ListBoxItem style in ThemeResources.xaml).
  Rerun: PASSED 2026-12-08 (every step covered, not in the written order; settings.json left with
  TMDB first and its token, TheTVDB with no key)

### Q-T3 — Find a show on TheTVDB
- **Description:** with TheTVDB first, Find searches it; a show's episodes and seasons come from
  TheTVDB; the folder is tagged {tvdb-N}; the match line names the source and the read date.
- **Steps:** Rip mode, Backup Directory F:\rips. Load Disc on LOONEY_TUNES_GOLDEN_DISC_1. Type
  "Looney Tunes" in the name box, Find. Expect: the list titled "Find: Looney Tunes (TheTVDB)",
  Looney Tunes (1929) marked TV, ending with "Search TMDB" and the No match line; under the list
  "Metadata provided by TheTVDB: TheTVDB.com", and the link opens thetvdb.com. Pick Looney Tunes
  (1929). Expect: the season box lists year seasons and Specials last; pick Season 1938. Expect: the
  match line "Matched: Looney Tunes (1929) (TV show, TheTVDB), Season 1938, read <today>". Apply,
  then set one title's Type to Episode and click its Name cell. Expect: the list shows Season 1938's
  episodes ("s1938e01 - ..."), English titles. Pick one, Apply (Save). Click Rip Disc. Expect: the
  confirm names the folder `Looney Tunes (1929) {tvdb-72514}\Season 1938`; Cancel. Claude checks
  disc.json ("Match" with "Source": "Tvdb", "Id": 72514, a "Read" date) and puts it back.
- **Result:** PASSED 2026-12-08 (disc.json: Source Tvdb, Id 72514, Read 2026-12-08, Season 1938,
  1,195 episodes). Andy ripped the disc rather than cancelling, so the record was kept. Andy: an
  opening took a very long time (which one: to find out); TheTVDB's three episode pages took under
  1 s together (measured 2026-12-08)

### Q-T4 — Search the next source
- **Description:** "Search <next source>" opens the next active source's list; TMDB's list shows
  TMDB's logo and notice.
- **Steps:** (TheTVDB first.) Load Disc on LEGEND OF DRUNKEN MASTER, Find, choose "Search TMDB".
  Expect: a new list titled "Find: ... (TMDB)" with TMDB's results, no "Search ..." line (no source
  after it), the No match line; under the list the TMDB logo and "This program uses TMDB and the TMDB
  APIs but is not endorsed, certified, or otherwise approved by TMDB."; clicking the logo opens
  themoviedb.org. Cancel. Expect: the disc as it was.
- **Result:** PASSED 2026-12-08 (disc.json unchanged)

### Q-T5 — A TheTVDB movie takes its TMDB tag
- **Description:** a movie picked on TheTVDB is tagged with the TMDB id from its TheTVDB record.
- **Steps:** (TheTVDB first.) Load Disc on BLUES_BROTHERS_DOM, Find "The Blues Brothers", pick the
  1980 movie. Expect: the main title greyed as "The Blues Brothers (1980) {tmdb-525}" and the match
  line "... (movie, TheTVDB) ...". Apply (Save). Claude checks disc.json ("Source": "Tvdb", "TmdbId":
  525) and puts it back.
- **Result:** PASSED 2026-12-08 (disc.json: Source Tvdb, Id 1868, TmdbId 525, Read 2026-12-08; titles named "The Blues Brothers (1980) {tmdb-525}"). Record put back

### Q-T6 — Multiple Titles row: movies, next source
- **Description:** a main title's Find searches movies only, offers the next source, and has no No
  match line.
- **Steps:** (TheTVDB first.) Load Disc on 1SCORPION_KING_2KULL_CONQUEROR, select The Scorpion King's main
  title, Find.
  Expect: TheTVDB's movies only, "Search TMDB" at the end, no No match line. Pick The Scorpion King
  (2002). Expect: the match line "Matched: The Scorpion King (2002) (TheTVDB), read <today>". Claude
  puts the record back.
- **Result:** first run saved a TMDB match (Id 9334, read 21:44:38), not TheTVDB's; Andy re-ran it.
  Rerun: PASSED 2026-12-08 (title 6: Source Tvdb, Id 621, TmdbId 9334, read 21:47:02). Record put back

### Q-T7 — An old match reads "read: unknown"
- **Description:** a match saved before the date was recorded says so.
- **Steps:** Load Disc on STAR TREK PICARD S1 D1. Expect: "Matched: Star Trek: Picard (2020) (TV show,
  TMDB), Season 1, read: unknown". Nothing is saved.
- **Result:** PASSED 2026-12-09 (disc.json unchanged)

### Q-T8 — About box credits
- **Description:** Help → About in the app's box style: the app's name largest, then TMDB's logo
  (smaller than the name) with the required notice, then TheTVDB's credit and link.
- **Steps:** Help → About. Expect: "Transcode Tools" at the top, the TMDB logo below it, smaller; the
  notice word for word as in Q-T4; "Metadata provided by TheTVDB: TheTVDB.com". Click the logo, then
  the link. Expect: themoviedb.org and thetvdb.com open. OK closes it.
- **Result:** PASSED 2026-12-09

### Q-T9 — No active source
- **Description:** Find with no active source says where to set one up.
- **Steps:** Preferences → Rip: untick both, OK. Find on any disc. Expect: "No Lookup Source": "No
  lookup source is set up. In Preferences → Rip, add a key for TMDB or TheTVDB and tick it." Tick
  both again, OK.
- **Result:** PASSED 2026-12-09. Andy: name the sites in the message, and a More information link to
  a wiki page on getting keys. Andy chose to change the message now and park the wiki page and link
  with Step 6. Message changed the same day to "... add a key for TMDB (themoviedb.org) or TheTVDB
  (thetvdb.com) and tick it."
  Rerun: PASSED 2026-12-09

### Q-T10 — TheTVDB refuses the key
- **Description:** a key TheTVDB no longer accepts (one that worked when it was Set, then stopped) is
  reported by name, and nothing is matched.
- **Setup:** Claude, with the app closed: settings.json copied to `settings.json.before-QT10`,
  TheTVDB first and Active with its key changed to "wrong" (Set checks a key with the site, so a
  wrong key can no longer be saved from Preferences; changed 2026-12-09).
- **Steps:** Run. Find on any disc. Expect: "TheTVDB refused the key. Check the TheTVDB key in
  Preferences → Rip." Nothing matched. Close the app; Claude puts settings.json back.
- **Result:** PASSED 2026-12-09 (Picard's disc.json unchanged)

### Q-T11 — TMDB first, as before
- **Description:** with TMDB first, Find works as before part 2, plus the source and read date.
- **Steps:** Preferences → Rip: select TMDB, Up, OK. Load Disc on LEGEND OF DRUNKEN MASTER, Find
  "Legend of Drunken Master". Expect: "Find: ... (TMDB)" with TMDB's logo and notice and "Search
  TheTVDB"; pick the 1994 movie. Expect: "The Legend of Drunken Master (1994) {tmdb-12207}" and
  "Matched: ... (movie, TMDB), read <today>". Claude puts the record back. settings.json keeps
  the sources as you leave them; `settings.json.before-groupQ` is deleted once the group passes.
- **Result:** PASSED 2026-12-09 (disc.json unchanged; not applied). The greyed name needs a row typed
  Main title: this disc had none, so row 2 was set to Main title during the test (the step assumed
  one; test-writing slip, not an app fault)

## Group R — Discs that span multiple seasons (ripping item 7 part 3, Andy 2026-12-09)

A box in Find's list, "This series has episodes from more than one season on a single disc", puts a
show on Preferences → Rip → "Discs that span multiple seasons" (or takes it off) when you Pick. A
disc that spans seasons asks no season, offers every season's episodes, rips each episode into its
own season's folder and extras into the show's folder. Plan: ripping item 7 part 3 in
Player_Integration_Plan.md; Reference doc: Rip Mode — Discs That Span Multiple Seasons.

Setup (Claude, before the tests): LOONEY_TUNES_GOLDEN_DISC_2's record (never named) copied to
`disc.json.before-groupR`. Sources as you left them after Q-T11: TMDB first, TheTVDB second.

### R-T1 — The box in Find's list
- **Description:** the box follows the selected line: enabled only on a TV show, ticked only for a
  listed show; ticked on Pick, the show goes on the list and no season is asked.
- **Steps:** Build and run. Rip mode, Load Disc on LOONEY_TUNES_GOLDEN_DISC_2. Type "Looney Tunes",
  Find. Expect: TMDB's list; the box above Cancel/Pick, greyed (TMDB's lines are movies). Select
  "Search TheTVDB", expect the box greyed; Pick it. Expect: TheTVDB's list, Looney Tunes (1929)
  marked TV selected, the box enabled and unticked. Select a movie line: greyed and unticked. Select
  "No match": greyed. Select Looney Tunes (1929), tick the box, Pick. Expect: no season box; the
  match line "Matched: Looney Tunes (1929) (TV show, TheTVDB), more than one season, read
  2026-12-09". Preferences → Rip. Expect: under "Discs that span multiple seasons", "Looney Tunes
  (1929), TheTVDB" with Remove. Cancel. Claude checks settings.json ("MultiSeasonShows" with
  Tvdb 72514).
- **Result:** PASSED 2026-12-09 (settings.json: MultiSeasonShows Tvdb 72514 "Looney Tunes" 1929)

### R-T2 — Naming across seasons
- **Description:** every season's episodes are offered; Apply takes episodes from two seasons; each
  rips into its own season's folder and an extra into the show's folder.
- **Steps:** (After R-T1.) Title 2: Type Episode, click its Name cell. Expect: the list starts at
  s1929e.. and runs through the later years; no specials. Pick any 1938 episode. Title 3: Episode,
  pick any 1950 episode. Title 17: Type Featurette, name it "Test". Apply (Save). Expect: saved, no
  message about seasons. Rip Disc. Expect: the confirm lists `Looney Tunes (1929) {tvdb-72514}\Season
  1938`, `...\Season 1950` and `Looney Tunes (1929) {tvdb-72514}` for the extra. Cancel. Claude checks
  disc.json ("SpansSeasons": true, no Season) and naming.log ("more than one season").
- **Result:** PASSED 2026-12-09 (disc.json: SpansSeasons true, Season null; naming.log disc line ends
  "more than one season"). Andy pressed OK on the confirm rather than Cancel, so the three titles
  ripped into F:\remux_test

### R-T3 — A listed show comes up ticked; Cancel keeps everything
- **Description:** Find on a listed show shows the box ticked; unticking leads to the season box,
  and cancelling it changes nothing.
- **Steps:** (After R-T2.) Find, Search TheTVDB. Expect: Looney Tunes (1929) selected with the box
  ticked. Untick it, Pick. Expect: the season box. Cancel. Expect: the match line still "... more
  than one season ..."; Preferences → Rip still lists Looney Tunes (1929); Cancel.
- **Result:** PASSED 2026-12-09 (run after the disc was put back from the R-T2 rip: ISO moved back
  from Completed\, record's Complete and file names cleared). Andy: Find on a disc already matched
  should search the match's source, not make him choose "Search TheTVDB"

### R-T4 — Remove in Preferences; a named disc keeps its answer
- **Description:** Remove takes a show off the list on OK only; a disc already named keeps spanning
  seasons.
- **Steps:** Preferences → Rip, Remove on Looney Tunes (1929). Expect: "No shows listed.". Cancel,
  reopen Preferences → Rip. Expect: still listed. Remove, OK. Reopen: "No shows listed."; Cancel.
  Load Disc on another disc, then Load Disc on LOONEY_TUNES_GOLDEN_DISC_2 again. Expect: the match
  line still "... more than one season ...", the named titles as saved.
- **Result:** first run: on screen as expected, but settings.json still listed Looney Tunes and was
  last written before R-T4; at 11:42 the app also still listed it, so the removal hadn't taken in
  memory either (Preferences' OK did save at 11:42:38). Cause not found; steps 3-4 rerun.
  Rerun: PASSED 2026-12-09 (settings.json written 11:43:39, MultiSeasonShows empty)

### R-T5 — Unticking takes a show off the list
- **Description:** a show ticked again goes back on the list; unticked on Pick it comes off and the
  season is asked as for any show.
- **Steps:** Find, Search TheTVDB, tick the box on Looney Tunes (1929), Pick. Expect: listed again
  in Preferences (Cancel). Find, Search TheTVDB: box ticked; untick, Pick. Expect: the season box;
  pick Season 1938. Expect: the match line "... Season 1938 ...". Preferences → Rip: "No shows
  listed."; Cancel. Claude puts the disc's record back.
- **Result:** PASSED 2026-12-09 (settings.json written 11:50:46, MultiSeasonShows empty; nothing Applied)

### R-T6 — No box on a Multiple Titles row
- **Description:** a main title's list finds movies, so it has no box.
- **Steps:** Load Disc on 1SCORPION_KING_2KULL_CONQUEROR, select The Scorpion King's main title,
  Find. Expect: no box above Cancel/Pick. Cancel.
- **Result:** PASSED 2026-12-09 (the disc's record was marked Complete, so Find was locked: Edit used
  first, record put back afterwards; a setup slip, not an app fault)

### R-T7 — Find asks the match's source first
- **Description:** (Andy, 2026-12-09, raised at R-T3.) A disc already matched searches its match's
  source first, whatever Preferences' order; when that source is turned off, a box says so and Find
  searches in Preferences' order. A disc with no match follows Preferences' order.
- **Steps:** (Sources: TMDB first, TheTVDB second, both ticked.) Close and rebuild, run.
  1. Load Disc on LOONEY_TUNES_GOLDEN_DISC_2, Find. Expect: TheTVDB's list straight away, ending
     with "Search TMDB". Cancel.
  2. Preferences → Rip: untick TheTVDB, OK. Find. Expect: "LOONEY TUNES was matched on TheTVDB, which
     is turned off in Preferences → Rip. Find will search TMDB instead." OK. Expect: TMDB's list with
     no "Search TheTVDB" line. Cancel.
  3. Preferences → Rip: tick TheTVDB, move it Up, untick TMDB, OK. Load Disc on STAR TREK PICARD S1
     D1, Find. Expect: "Picard was matched on TMDB, which is turned off in Preferences → Rip. Find
     will search TheTVDB instead." OK, then TheTVDB's list. Cancel.
  4. Preferences → Rip: tick TMDB, OK (TheTVDB stays first). Find on Picard. Expect: TMDB's list
     straight away, ending with "Search TheTVDB". Cancel.
  5. Load Disc on LEGEND OF DRUNKEN MASTER (no match), Find. Expect: TheTVDB's list (Preferences'
     order). Cancel. Set the sources back as you want them.
- **Result:** PASSED 2026-12-09

## Group S — TheTVDB's DVD order (ripping item 7 part 4, Andy 2026-12-09)

On a disc that spans seasons, matched on TheTVDB, Find also reads the show's DVD order (TheTVDB keeps
Looney Tunes' Golden Collection disc by disc). The first episode picked tells the app which disc it
is: every other row's list narrows to that disc's cartoons, in disc order, ending with "Show every
season". Clearing the row that set it brings the full list back. Apply saves the disc. Plan: ripping
item 7 part 4 in Player_Integration_Plan.md; Reference doc: Rip Mode — Discs That Span Multiple
Seasons.

Setup (Claude): LOONEY_TUNES_GOLDEN_DISC_2's record (never named) copied to
`disc.json.before-groupS`. Sources: TheTVDB first. Measured 2026-12-09: Volume 1 Disc 2 is TheTVDB's
DVD disc 2 ("Daffy Duck"), 16 entries: 1-14 the disc's cartoons in disc order (Duck Amuck s1953e06
first, Dough for the Do-Do s1949e23 second), 15 Rhapsody in Rivets s1941e39, 16 A Hitch in Time
s00e39 (a special).

Changed during the tests (Andy, 2026-12-09, after S-T2): the DVD order is read for every TheTVDB show
that has one. On a disc that doesn't span seasons, the season box offers the DVD seasons ("DVD Season 1
(aired seasons 1-2)"); Episode rows offer that DVD season's episodes in DVD order, each named and filed
by its aired season; Apply's check becomes "one DVD season"; extras go in the folder numbered like
the DVD season. Measured: Futurama's DVD seasons cross aired seasons; Picard's and Firefly's match
them; SPY x FAMILY has none. Whole group rerun from S-T1 after the change.

### S-T1 — Find reads the DVD order
- **Steps:** Close, rebuild, run. Load Disc on LOONEY_TUNES_GOLDEN_DISC_2. Type "Looney Tunes", Find
  (TheTVDB's list), tick the box on Looney Tunes (1929), Pick. Expect: no season box; the status line
  "... more than one season, DVD order on 26 discs. Apply to save it."
- **Result:** first run: the box wasn't ticked at Pick, so the season box opened as designed.
  Rerun with it ticked: PASSED 2026-12-09. Andy: if there is a DVD order it should be offered (built:
  DVD seasons on any TheTVDB show). Rerun after that change: PASSED 2026-12-09

### S-T2 — The first pick narrows the other rows
- **Steps:** Title 2: Type Episode, click its Name cell. Expect: the full list (every season), no
  "Show every season" line. Type "Duck Amuck", pick "s1953e06 - Duck Amuck". Title 3: Type Episode,
  click its Name cell. Expect: only disc 2's cartoons, in disc order, starting "s1949e23 - Dough for
  the Do-Do" and ending "s1941e39 - Rhapsody in Rivets" (14 lines; Duck Amuck is on title 2), then
  "Show every season". Pick Dough for the Do-Do. Title 4: Type Special, click its Name cell. Expect:
  "s00e39 - A Hitch in Time" and "Show every season". Esc.
- **Result:** PASSED 2026-12-09. Rerun after the DVD-season change: PASSED 2026-12-09

### S-T3 — Show every season
- **Steps:** Title 4: Type Episode, click its Name cell, click "Show every season". Expect: the list
  opens to every season (starting at s1929...), the edit still open. Esc.
- **Result:** PASSED 2026-12-09

### S-T4 — Clearing the rows that set the disc
- **Description:** a row is narrowed by the other rows' episodes, so the full list comes back once
  no other row holds a cartoon on the disc.
- **Steps:** Click title 2's Name cell. Expect: disc 2's cartoons (title 3 holds one), Duck Amuck
  among them, then "Show every season". Esc. Clear title 2's and title 3's names (empty, Enter).
  Title 4: Type Episode, click its Name cell. Expect: the full list, no "Show every season". Esc.
- **Result:** PASSED 2026-12-09

### S-T5 — Apply saves the disc
- **Steps:** Title 2 "s1953e06 - Duck Amuck", title 3 "s1949e23 - Dough for the Do-Do" (picked again),
  Apply (Save). Rip Disc. Expect: the confirm lists `Looney Tunes (1929) {tvdb-72514}\Season 1953`
  and `...\Season 1949`. CANCEL. Claude checks disc.json ("DvdOrder" entries, "DvdDisc": 2) and
  naming.log ("DVD order on 26 discs, DVD disc 2"), then puts the record back.
- **Result:** FAILED 2026-12-09: disc.json right (DvdOrder 394 entries, DvdDisc 2; titles 2-4
  named s1953e06, s1949e23, s1950e21), but naming.log had no "DVD disc 2": the disc's name had been
  applied at 12:26 (after S-T1), so this Apply wrote no disc line, and the DVD disc change had no line
  of its own. (Title 4 had to be named: a Type can't be cleared, a bug found here, on the list.)
  Fixed the same day: a DVD disc change with the disc's name already saved gets its own line, "DVD
  disc 2". Rerun steps: Claude puts the record back; Find, tick, Pick, Apply (the disc only); then
  name titles 2 and 3 as above, Apply. Expect: naming.log "DVD disc 2" after the title lines' Apply.
  Rip Disc confirm as above, CANCEL.
  Rerun: PASSED 2026-12-09 (disc.json DvdDisc 2, 394 entries; confirm as expected). Both Applies
  landed as one (12:37:51), so the new line was checked separately: title 2 changed to s1946e02
  Baseball Bugs (DVD disc 1) and Applied: naming.log "DVD disc 1" with no disc line (12:40:26).
  Andy also had to pick title 3 again (Rabbit Seasoning); why, to find out. Record put back

### S-T6 — DVD seasons in the season box
- **Description:** a TheTVDB show with a DVD order, on a disc that doesn't span seasons, is given its
  DVD seasons; its Episode rows offer the DVD season's episodes; extras go in the folder numbered
  like the DVD season.
- **Setup:** Claude copied STAR TREK PICARD S1 D1's record to `disc.json.before-groupS`.
- **Steps:** (TheTVDB first.) Load Disc on STAR TREK PICARD S1 D1. Find "Star Trek Picard": its record
  is matched on TMDB, so TMDB's list opens first (R-T7); choose "Search TheTVDB". Leave the box
  unticked; pick Star Trek: Picard (2020) (TV). Expect: the season box lists "DVD Season 1 (aired
  season 1)", "DVD Season 2 (aired season 2)", "DVD Season 3 (aired season 3)" and "Specials (Season
  00)". Pick DVD Season 1. Expect: the match line "... (TV show, TheTVDB), DVD Season 1, read
  2026-12-09". If Apply offers to clear names that don't fit, Clear names. Title 4: Type Episode,
  click its Name cell. Expect: "s01e01 - Remembrance" to "s01e10 - Et in Arcadia Ego (2)", no "Show
  every season". Pick Remembrance. Title 3: Type Featurette, name "Test". Apply (Save). Rip Disc.
  Expect: the confirm lists `Star Trek - Picard (2020) {tvdb-364093}\Season 01` for both. CANCEL.
- **Result:** first run not valid (2026-12-09): the steps missed that Picard's record is matched on
  TMDB, so Find opened TMDB's list and the TMDB show was picked (no DVD order, Season 1, TMDB id).
  Steps corrected (Search TheTVDB); record put back for the rerun
  Rerun: PASSED 2026-12-09 (disc.json: TheTVDB 364093, Season 1, SeasonIsDvd true, DvdOrder 30;
  naming.log "DVD Season 1, DVD order on 3 discs")

### S-T7 — One DVD season per disc
- **Description:** an episode typed from outside the disc's DVD season is refused at Apply.
- **Steps:** (After S-T6.) Title 5: Type Episode, type "s02e01 - The Star Gazer" without picking, Enter.
  Apply. Expect: the "did you mean" box doesn't stop it; then "This disc is set to DVD Season 1, but
  these episodes are not: title 5 s02e01 - The Star Gazer ..." and nothing saved. Esc/Cancel out.
  Claude puts Picard's record back.
- **Result:** PASSED 2026-12-09 (title 5 unchanged in disc.json; record put back)

## Group T — Clearing a title's type and name (plan item 12, Andy 2026-12-09)

Found in S-T5: once a row had a Type it couldn't go back to none, and a saved name couldn't be cleared.
Now the Type list starts with a blank line; picking it empties the type and name, so the row looks as
before a type was chosen, and Apply clears a saved title (not ripped until named again; naming.log
"name cleared"; a ripped file is left on disk and the record no longer links to it). A row with a type
and an empty Name is refused at Apply: "Title X with Type Episode has no name. Either enter a name or
clear the type."

Setup (Claude): the records of STAR TREK PICARD S1 D1 and 1SCORPION_KING_2KULL_CONQUEROR copied to
`disc.json.before-groupT`. Picard's titles 4, 5, 6, 8, 12, 15 are named and ripped (green), 11 named
only.

### T-T1 — The blank line on an unsaved row
- **Steps:** Close, rebuild, run. Load Disc on STAR TREK PICARD S1 D1. Title 7: Type Featurette, type
  "Test" in its Name, Enter. Then Type: pick the blank line at the top. Expect: Type and Name both
  blank, as an untouched row. Apply stays greyed (nothing to save).
- **Result:** PASSED 2026-12-15

### T-T2 — Clearing a saved, ripped title
- **Steps:** Title 5 ("Maps and Legends", Other, green): pick the blank line. Expect: Type and Name
  blank. Apply. Expect: "Clear the names?" with "Names cleared, not ripped until named again: title
  5", button Clear. Clear. Expect: title 5 no longer green. Claude checks disc.json (title 5 no name,
  no FileName), naming.log ("title 5 name cleared (was "Maps and Legends-other"), file left on disk:
  ...") and that the file is still in F:\remux_test.
- **Result:** PASSED 2026-12-15 (disc.json, naming.log and the file on disk checked)

### T-T3 — A type with no name is refused
- **Steps:** Title 6 ("The End is the Beginning", Other): empty its Name cell, Enter. Expect: Apply
  enabled. Title 7: Type Featurette, no name. Apply. Expect: "Cannot Apply" listing "Title 6 with Type
  Other has no name. Either enter a name or clear the type." and the same for title 7 with Type
  Featurette; nothing saved. Load Disc on another disc (don't save), then Picard again.
- **Result:** PASSED 2026-12-15

### T-T4 — Multiple Titles row
- **Steps:** Load Disc on 1SCORPION_KING_2KULL_CONQUEROR, Edit. Title 12 (Kull the Conqueror, main
  title): open Type. Expect: the blank line above Main title. Pick it, Apply, Clear. Claude checks
  disc.json (title 12 cleared, no FileName) and that Kull's file is still in F:\remux_test, then puts
  both records back.
- **Result:** PASSED 2026-12-15 (record put back). Kull's file is on disk as `...-480p.mkv`, renamed by Remux's
  resolution append since the rip, so the path naming.log gives as "left on disk" no longer exists

## Group U — Remux title metadata (Andy 2026-12-15)

Found in the first end-to-end run (SERGEANT_YORK, 2026-12-14): the movie's title metadata was
"Sergeant York (1941) {tmdb", in the Remux and the Transcoded file. Remux cut the file name at its
first dash. Now the `{...}` tags are dropped, then the ending after the last dash when it is a
resolution or an extras type; any other dash stays. File and folder names are not touched.

### U-T1 — Title metadata in View Command
- **Description:** the `--title` Remux builds for a tagged movie and for a TV episode. Nothing is run.
- **Steps:** Close, rebuild, run. Remux mode, Input F:\remux_test, Output F:\rips\remux_out_test.
  1. Select 1776 (1972) {tmdb-14902}, then the Director's Cut file, View Command. Expect:
     `--title "1776 (1972)"`.
  2. Select Looney Tunes (1929), Season 1938, the Porky's Poppa file. Tick its audio track if it
     isn't ticked, Save Settings, View Command. Expect:
     `--title "Looney Tunes (1929) - s1938e02 - Porky's Poppa"`.
- **Result:** PASSED 2026-12-15

### U-T2 — Title metadata, whole chain
- **Description:** the title inside the finished files, on the next disc taken from backup to
  Transcode.
- **Steps:** Rip, Remux (settings saved for the movie) and Transcode a disc as usual. Claude reads the
  title from the Remux and the Transcoded file. Expect: the movie's name and year, nothing cut off.
- **Changed steps (Andy, 2026-12-17):** no new disc; Transcode the Porky's Poppa file the fixed Remux wrote on 2026-12-15
  (Input F:\rips\remux_out_test, Output F:\rips\transcode_out_test).
- **Result:** PASSED 2026-12-17: the Remux and the Transcoded file both hold "Looney Tunes (1929) - s1938e02 - Porky's Poppa";
  10,939 frames in, 10,939 out.

## Group V — The backup opened once for all its titles (plan item 11, Andy 2026-12-15)

Rip Disc opens the backup once in MakeMKV (`makemkvcon guiserver`) and saves its titles one after
another, where each title used to open it again. The row, colours, names, checks and logs stay as they
were; "opening" shows once per disc. Cancel loses only the title being saved. If MakeMKV won't take the
connection, rip.log says so and each title gets its own run, as before.

Setup (done by Claude 2026-12-15): names put on THE_CENTENNIAL, SB30NNW1 and
LOONEY_TUNES_GOLDEN_DISC_2, and three of STAR TREK PICARD S1 D1's ripped titles set back to not ripped
(title 11, which can't be checked, unnamed); records backed up as `disc.json.before-groupV`.
Output for all: F:\rips\rip_out_test. F:\rips\refuse_connection.bat stands in for a MakeMKV that
refuses the connection.

### V-T1 — Cancel, then finish a DVD
- **Steps:** Close, rebuild, run. Rip mode, Backup F:\rips, Output F:\rips\rip_out_test. Load Disc on
  LOONEY_TUNES_GOLDEN_DISC_2 (five titles named), Rip Disc, Confirm.
  1. Cancel while the row reads "(1/5) opening". Expect: "Cancelled: 0 of 5 ripped".
  2. Load Disc, Rip Disc again. Expect: "opening" once, then each title's percentage with no
     "opening" between. Cancel while it reads (4/5) or (5/5) ripping. Expect: "Cancelled: 3 of 5
     ripped" (or 4).
  3. Load Disc, Rip Disc again. Expect: only the titles left are ripped; the disc completes and leaves
     the list. Claude checks rip.log, the sizes and that nothing is left in Ripping\.
- **Result:** FAILED 2026-12-15: Cancel during "opening" showed "Cancelling..." and the disc ripped all five
  titles (sizes as expected).
- **Remediation:** Cancel was looked at only when MakeMKV was slow to answer, and while it opens or saves
  it never is. Now looked at before every wait (MakeMkvLink.Receive).
- **Changed steps:** step 2's Cancel came during title 3, so 2 of 5 were ripped and the last run ripped 3.
- **Rerun result:** PASSED 2026-12-15

### V-T2 — A Blu-ray and a DVD at once
- **Steps:** Preferences, Rip, Discs ripped at once: 2. Load Disc on THE_CENTENNIAL, Rip Disc, Confirm;
  straight away Load Disc on STAR TREK PICARD S1 D1, Rip Disc, Confirm. Expect: both rows run
  together, each showing "opening" once; both complete and leave the list. Claude checks both logs and
  Picard's sizes against its earlier rips.
- **Result:** PASSED 2026-12-15

### V-T3 — MakeMKV refuses the connection
- **Steps:** Preferences: note the MakeMKV path, set it to F:\rips\refuse_connection.bat, save. Load
  Disc on SB30NNW1 (two titles named), Rip Disc, Confirm. Expect: both titles rip, each showing
  "opening" first; the disc completes. Put the path back
  (C:\Program Files (x86)\MakeMKV\makemkvcon64.exe) and Discs ripped at once to 1. Claude checks
  rip.log says why each title got its own run, then puts the records and ISOs back.
- **Result:** PASSED 2026-12-15 (records and ISOs put back)

## Group W — Blu-ray size check (plan item 9, Andy 2026-12-15)

A Blu-ray title of a minute or longer is now rejected when its file is outside 0.85-1.10 of its size
on the disc; until now the ratio was only logged. DVDs are unchanged. Andy agreed to ship it without
extensive testing and adjust the range later if needed.

### W-T1 — The next Blu-ray rip
- **Description:** a normal rip isn't rejected for its size. Done with the next Blu-ray, no test run
  of its own.
- **Steps:** Rip a Blu-ray as usual. Claude checks rip.log's ratios. Expect: no title rejected for its
  size.
- **Result:** PASSED 2026-12-29 by the logs: no Blu-ray title rejected for its size (Andy)

## Group X — Renaming a disc at Backup (plan item 8, Andy 2026-12-15)

A backup is named from the disc's label, so a second disc with the same label could only overwrite the
first. The "already exists" and "has been processed before" boxes now read Cancel, Rename, Overwrite;
Rename asks for the disc's own name. A name being backed up right now is caught from the start, by its
reserve file, and offers no Overwrite. (A first version, one box whose line and button changed with the
name typed, was dropped before testing: cluttered.)

### X-T1 — Rename a disc whose label is used
- **Steps:** Close, rebuild, run. Rip mode, Backup F:\rips. Looney Tunes Golden Collection disc 2 in a
  drive, Backup. Expect: "LOONEY_TUNES_GOLDEN_DISC_2 already exists.", Cancel, Rename, Overwrite, Cancel
  the default.
  1. Rename. Expect: "Name this disc:" with the label selected. Type `What: Ever?`, Backup. Expect: a
     warning naming the characters, then the box again.
  2. Type `SERGEANT_YORK`, Backup. Expect: "SERGEANT_YORK has been processed before.", the same three
     buttons.
  3. Rename, type `Looney Tunes Test`, Backup. Expect: the backup starts. Do X-T2 while it runs, then let
     it and the info run finish. Expect: a new row Looney Tunes Test, Ready; the
     LOONEY_TUNES_GOLDEN_DISC_2 row still there. Load Disc on it. Expect: it plays, and the name above
     the titles reads Looney Tunes Test.
  Claude checks backup.log, the record and that the old backup is untouched, then removes the test disc.
- **Result:** PASSED 2026-12-15

### X-T2 — A name being backed up
- **Steps:** While X-T1's backup runs, Sergeant York in the other drive, Backup. Expect:
  "SERGEANT_YORK has been processed before." Rename, type `Looney Tunes Test`, Backup. Expect: "Looney
  Tunes Test is being backed up now.", Cancel and Rename only. Cancel. Expect: nothing starts and the
  first backup carries on.
- **Result:** PASSED 2026-12-15

## Group Y — Publishing with the player (plan item 10, Andy 2026-12-15)

The release is a zip: the exe with VLC's `libvlc\` folder beside it. Only the 64-bit VLC is included,
and the native DLLs are no longer packed into the exe.

### Y-T1 — The published app plays discs
- **Steps:** Publish to F:\rips\publish_test (command in docs\Creating_a_Release.md, with that folder),
  close the Debug app, start TranscodeTools.exe there. Expect: it opens like a first run, with empty
  settings. Rip mode, Backup F:\rips. Load Disc on THE_CENTENNIAL (DVD). Expect: its menu plays and the
  keys work. Load Disc on STAR TREK PICARD S1 D1 (Blu-ray). Expect: the same. Claude checks the folder's
  contents and size, that libvlc.dll was loaded from it, and removes the folder.
- **Result:** FAILED 2026-12-15 at the publish: warning NETSDK1236 and none of VLC's 325 DLLs in the
  folder. Not started.
- **Remediation:** .NET SDK 11 (Reliant's) neither packs the DLLs into the exe nor copies them beside it;
  SDK 10 copied them. The project file now marks VLC's files ExcludeFromSingleFile. With SDK 11 in
  Claude's workspace: all 325 DLLs, no warning.
- **Rerun result:** PASSED 2026-12-15 (no warnings, 325 DLLs)

## Group Z — Tool paths asked for by mode (plan item 10, Andy 2026-12-15)

Setup (Claude): the Debug settings.json kept as `settings.json.before-groupZ`, and a copy with all the
tool paths emptied put in its place. Restored when the group passes.

### Z-T1 — Start-up asks for nothing
- **Description:** no path check at start-up; the optional tools' buttons are greyed.
- **Steps:** Start the Debug app and choose Remux mode. Expect: no box, no Preferences window. Open in
  MPV and Open in SubtitleEdit are greyed; hovering over each says its path isn't set.
- **Result:** PASSED 2026-12-15

### Z-T2 — Remux asks for its tools
- **Description:** the check when an Input folder is chosen; Cancel; the box returning.
- **Steps:** Choose F:\remux_test as Input. Expect: a box listing mkvmerge and ffprobe, "no path set",
  and nothing else. Cancel. Expect: no folders listed, the Input box empty. Choose it again, Open
  Preferences. Expect: Tool Paths, each path with a line saying what needs it, no MKVPropEdit. Set
  mkvmerge only, OK. Expect: the box again, ffprobe only. Open Preferences, set ffprobe, OK. Expect:
  the folder loads.
- **Result:** PASSED 2026-12-15

### Z-T3 — Transcode asks for ffmpeg only
- **Description:** another mode's check; a path to a file that isn't there.
- **Steps:** Transcode mode, choose F:\remux_test as Input. Expect: a box listing ffmpeg only. Open
  Preferences, set ffmpeg to C:\bin\nothere.exe, OK. Expect: "not found at C:\bin\nothere.exe". Open
  Preferences, set it right, OK. Expect: the folder loads.
- **Result:** PASSED 2026-12-15

### Z-T4 — Backup asks for MakeMKV
- **Description:** Rip's check.
- **Steps:** Rip mode, Backup F:\rips, any disc in the drive, Backup. Expect: a box listing MakeMKV
  only (mkvmerge is set by now). Cancel. Expect: no backup starts.
- **Result:** PASSED 2026-12-15

### Z-T5 — Subtitle Edit's button, and a run
- **Description:** an optional tool set later; Remux works as before.
- **Steps:** Preferences, set Subtitle Edit, OK. Remux mode. Expect: its button is on, MPV's still
  greyed. Choose F:\remux_test, select a file, Open in SubtitleEdit. Expect: it opens the file. Run
  Remux on one small file. Expect: no tools box, and it finishes.
- **Result:** PASSED 2026-12-15

### Z-T6 — Rip finds MakeMKV by itself
- **Description:** the folder check in Rip, and the search with no path set. Z-T1..Z-T5 passed before the
  search was added.
- **Steps:** With no MakeMKV path, Rip mode, choose F:\rips as Backup. Expect: no box, the discs listed.
  Preferences, Tool Paths. Expect: MakeMKV is C:\Program Files (x86)\MakeMKV\makemkvcon64.exe.
- **Result:** PASSED 2026-12-15

### Z-T7 — A wrong path, found elsewhere
- **Description:** the box with OK, Open Preferences and Cancel.
- **Steps:** Preferences, set MakeMKV to C:\bin\nothere.exe, OK. Rip mode, choose F:\remux_test as Output.
  Expect: a box with both paths and Cancel, Open Preferences, OK. Cancel. Expect: the Output box is as it
  was. Choose it again, Open Preferences. Expect: Preferences opens; close it with OK, changing nothing.
  Expect: the box again. OK. Expect: the folder is set, and Preferences has the right path.
- **Result:** PASSED 2026-12-15

### Z-T8 — Where buttons, and nothing found
- **Description:** Where uses the same search and no longer blanks the box; the plain box after a search.
- **Steps:** Preferences, press Where beside each tool and note which change. Expect: no box goes blank;
  MakeMKV keeps its path. Set ffmpeg to C:\bin\nothere.exe and press its Where. If it fills in, put
  nothere.exe back. OK. Transcode mode, choose F:\remux_test as Input. Expect: the three-button box when
  Where found ffmpeg; otherwise "not found at C:\bin\nothere.exe" with Cancel and Open Preferences. Put
  ffmpeg right from there. Expect: the folder loads.
- **Result:** PASSED 2026-12-15

### Z-T9 — Rip Disc's check comes first
- **Description:** the check left at Rip Disc for a tool gone since the folder was set. It comes before its
  questions, so a setting changed in Preferences on the way counts.
- **Steps:** Rip mode, Backup F:\rips, an Output folder set, Load Disc on STAR TREK PICARD S1 D1 (one title
  named, not ripped). Preferences, set MakeMKV to C:\bin\nothere.exe, OK. Rip Disc. Expect: the
  three-button box before any other question. Open Preferences, Where beside MakeMKV, tick Disable
  automatic move of completed folders, OK. Expect: the Rip Disc confirm, with nothing about moving its ISO.
  Cancel, and untick the setting.
- **Result:** PASSED 2026-12-15

## Group AA — Click selection (Andy 2026-12-15)

### AA-T1 — Three clicks select the line
- **Description:** every text box: two clicks the word, three the whole line, a wrapped one included.
- **Steps:** (1) Preferences, Tool Paths, click a path three times, then four. Expect: all of it selected
  both times; typing replaces it. Cancel. (2) Remux, select a file with saved settings, View Command, narrow
  the window so a line wraps, three clicks on it. Expect: the whole line selected on every row it covers,
  and no other line. (3) In the same window two clicks on a word. Expect: the word. (4) Rip mode, right-click
  a disc, Show Output after Load Disc, shrink the window until it has a scroll bar, and click the bar quickly. Expect: it scrolls and
  selects nothing.
- **Result:** PASSED 2026-12-15

## Group AB — The player keys switch (Andy 2026-12-15)

### AB-T1 — M and S in Debug
- **Description:** a Debug build always takes M and S.
- **Steps:** Debug build, Rip mode, Backup F:\rips, Load Disc on LEGEND OF DRUNKEN MASTER, choose English,
  click the player. S while the warning (00005) plays. Expect: it ends and the next clip starts. Start the
  movie from the menu, then M. Expect: the disc's menu.
- **Result:** PASSED 2026-12-15

### AB-T2 — M and S off in Release
- **Description:** a Release build ignores them; the arrows and Enter still work.
- **Steps:** Visual Studio's Debug box to Release, rebuild, start it. The same disc and steps. Expect: S does
  nothing to the warning, M does nothing during the movie, and the arrows and Enter work the menu.
- **Result:** PASSED 2026-12-15

### AB-T3 — Release with --player-keys
- **Description:** the switch.
- **Steps:** Close the app. Start the Release exe from a command prompt with --player-keys after it. The same
  disc and steps. Expect: S and M work as in AB-T1.
- **Result:** PASSED 2026-12-15

## Group AC — Java for Blu-ray menus (Andy 2026-12-15)

The two .bat files are in C:\temp\Claude\vlc_menu_probe. They start the Debug build with Java hidden from it
alone; nothing in Windows changes.

### AC-T1 — No Java: the box
- **Description:** the box on a disc that needs Java, what the disc then does, and no box on one that doesn't.
- **Steps:** Close the app, run test_java_hidden.bat. Rip mode, Backup F:\rips, Load Disc on LEGEND OF DRUNKEN
  MASTER. Expect: Java Not Found, soon after. OK. Note what plays (expected: the movie, no menu). Load it
  again, Get Java. Expect: the box again, and adoptium.net in the browser. Load Disc on STAR TREK PICARD S1
  D1. Expect: its menu, no box.
- **Result:** PASSED 2026-12-15 (it played the 1:42:30 movie from the start, no menu)

### AC-T2 — Java on PATH only
- **Description:** the app finds Java on PATH and passes it to VLC when JAVA_HOME isn't set.
- **Steps:** Close the app, run test_java_on_path.bat. Load Disc on LEGEND OF DRUNKEN MASTER. Expect: no box,
  and its language screen and menu as usual.
- **Result:** PASSED 2026-12-15

### AC-T3 — Java as normal
- **Description:** nothing changes with JAVA_HOME set.
- **Steps:** Close the app, start it the usual way. The same disc. Expect: as AC-T2.
- **Result:** PASSED 2026-12-15

## Group AD — The DVD plugin without libdvdcss (Andy 2026-12-15)

### AD-T1 — DVDs with our own plugin
- **Description:** menus, playing and picks on the plugin built by tools/dvd_plugin.
- **Steps:** Rebuild (Debug). Rip mode, Backup F:\rips. Load Disc on THE_CENTENNIAL, SB30NNW1,
  1SCORPION_KING_2KULL_CONQUEROR and LOONEY_TUNES_GOLDEN_DISC_2 in turn. On each: the menu comes up, the
  arrows and Enter work it, a title plays, and back on the menu the pick lands on its row.
- **Result:** PASSED 2026-12-15

### AD-T2 — The plugin and licenses in a publish
- **Description:** what the release zip will hold.
- **Steps:** At the release publish. Expect: libdvdnav_plugin.dll and no libdvdread_plugin.dll under
  libvlc, and licenses\ with README, LICENSE, GPL-2.0 and LGPL-2.1.
- **Result:** PASSED 2026-12-17, on the 2.0.0 publish (commit 4ef750c)

## Group AE — The play window (Andy 2026-12-15)

### AE-T1 — The play window's controls
- **Description:** Play, the controls and the keys; MPV gone.
- **Steps:** Preferences, Tool Paths. Expect: no MPV. Remux, choose an Input folder, select a file, Play. Expect:
  a window with picture and sound. Pause and play with the button and Space; click and drag the seek bar; Left
  and Right; the volume; resize the window. Expect: each works, and the picture fills the window.
- **Result:** PASSED 2026-12-15

### AE-T2 — Audio and subtitle tracks
- **Description:** every track, and switching.
- **Steps:** A file with two or more audio tracks and subtitles. Expect: the lists match the main window's, in
  its order. Switch audio: the sound changes. Switch subtitles, then Off: they show, then go. Tick a track in
  the main window while it plays. Expect: it ticks, and the file plays on.
- **Result:** PASSED 2026-12-15

### AE-T3 — Another file, and closing
- **Description:** one window; the file let go.
- **Steps:** With it open, select another file, Play. Expect: the same window plays it. Esc, then rename that file
  in the app. Expect: it renames. Play again, then close the app with the window open. Expect: both close.
- **Result:** PASSED 2026-12-15

### AE-T4 — Play first, then a Blu-ray
- **Description:** Blu-ray picks when the play window used VLC first.
- **Steps:** Start the app. Remux, Play a file, close the window. Rip mode, Backup F:\rips, Load Disc on LEGEND OF
  DRUNKEN MASTER, pick a title from its menu, and stop it or let it end. Expect: the pick lands on its row.
- **Result:** PASSED 2026-12-15

## Group AF — Fixes found checking the guide (Andy 2026-12-15)

Test files: F:\rips\af_test (Input) and F:\rips\af_out, af_out2 (Outputs), removed when the group passes.

### AF-T1 — Title case rules
- **Description:** small words, Roman numerals, whole-word acronyms, and the movie file renamed with its folder.
- **Steps:** Remux, Input F:\rips\af_test. Expect: one name in the Title Case Corrections box, "the lord of the
  rings (2001)" to "The Lord of the Rings (2001)". Apply, then click that folder. Expect: its file reads "The
  Lord of the Rings (2001)-1080p" and its featurette "The Making Of". Rocky III, Isaac Asimov and The Return of the King keep their names.
- **Result:** PASSED 2026-12-16

### AF-T2 — Subtitle order
- **Description:** a dragged subtitle order is saved, restored and used in the output.
- **Steps:** Output F:\rips\af_out. Select the Rocky III file. Tick an audio track and all three subtitles, drag
  Third to the top, Save. Click another file, then back. Expect: Third, First, Second. File, Run Remux, tick
  Rocky III, Start. Then Input F:\rips\af_out and select the file. Expect: Third, First, Second.
- **Result:** PASSED 2026-12-16

### AF-T3 — Always Convert to HEVC
- **Description:** off, a file with no settings is copied; on, it is transcoded. MKVMerge Defaults is gone.
- **Steps:** Preferences, Remux tab. Expect: only MKVMerge Options and RoboCopy Defaults. Encode tab, untick
  Always Convert to HEVC, OK. Transcode, Input F:\rips\af_test, Output F:\rips\af_out2. Run Transcode, tick
  Isaac Asimov, Start. Expect: a robocopy command. Tick the setting again, run The Return of the King.
  Expect: an ffmpeg command.
- **Result:** PASSED 2026-12-16. The setting no longer copies files (Andy, 2026-12-30); BP-T1 and BP-T2 replace this test.

### AF-T4 — Publishing the wiki
- **Description:** `tools\publish_wiki.bat` puts the repo's pages on the wiki.
- **Steps:** At the release: run it, check the list of changes, press Y. Expect: Help, User Guide opens the new
  pages, and their links work. Preferences, Rip, a source's More information opens the Lookup Keys page.
- **Result:** PASSED 2026-12-17: the pages went to the wiki with 2.0.0 (Andy, 2026-12-29)

### AF-T5 — Burning: text greyed out, deinterlacing
- **Description:** a text subtitle can't be burned; an interlaced source is deinterlaced when one is.
- **Steps:** Transcode, Input F:\rips\af_test, Output F:\rips\af_out2. Select Burn Test. Expect: the subrip
  track's Burn is greyed, with a tooltip; the dvd_subtitle ones aren't. Tick Burn on the first, View Command.
  Expect: yadif_cuda before scale_cuda. Save, run it, play the output. Expect: the subtitle is in the picture,
  in time, with no comb lines on movement.
- **Result:** FAILED 2026-12-16: a green bar of 16 columns down the right side; the rest as expected.
- **Remediation:** the width is trimmed as the height is, both worked out from 32 (see the reference doc, Subtitles).
- **Rerun steps:** as above; the command has hevc_metadata=crop_right=16. Expect: no bar on any side.
- **Rerun result:** PASSED 2026-12-16

### AF-T6 — Resolution label by width
- **Description:** 1920x800 is 1080p.
- **Steps:** Remux, Input F:\rips\af_test. Click Wide Test (2000). Click it again. Expect: its file ends -1080p.
- **Result:** PASSED 2026-12-16

### AF-T7 — Files in a show's own folder
- **Description:** they are listed, renamed, run and moved.
- **Steps:** Remux, Output F:\rips\af_out. Open Test Show (2020). Expect: Season 01 and Not in a season. Click Not
  in a season. Expect: The Making of the Show under Featurette. Run Remux, tick only Not in a season, Start.
  Expect: the file in af_out\Test Show (2020), and moved to af_test\Completed\Test Show (2020); Season 01 stays.
- **Result:** PASSED 2026-12-16

### AF-T8 — Burning into 1080p: no green bar
- **Description:** the crop for the GPU's padded lines is in the command.
- **Steps:** Transcode, Input F:\rips\af_test, Output F:\rips\af_out2. Select Green Bar Test, tick Burn, View
  Command. Expect: hevc_metadata=crop_bottom=8. Save, run it, play the output. Expect: no green bar at the bottom.
- **Result:** PASSED 2026-12-16

### AF-T9 — HDR10 is kept
- **Description:** an HDR10 file transcodes and keeps its mastering display and light level; ffmpeg's own decoder in
  place of cuvid (Andy 2026-12-16).
- **Steps:** Transcode, Input F:\rips\af_test, Output F:\rips\af_out2. Select HDR Test, View Command. Expect: `-c:v hevc`
  before the input, no -master_display or -max_cll. Run Transcode, tick HDR Test, Start. Expect: it finishes. Claude
  reads the output's HDR values against the source's. Expect: the same.
- **Result:** PASSED 2026-12-16

### AF-T10 — A DVD that names its color format late
- **Description:** the first three minutes of Dexter S05E01, which stopped after 18 frames with cuvid.
- **Steps:** The same folders. Run Transcode, tick DVD Color Test, Start. Expect: it finishes. Play the output. Expect: it
  plays to the end, with normal colors and no comb lines. Claude checks its length, and that its color label isn't gbr.
- **Result:** PASSED 2026-12-16

### AF-T11 — A whole Blu-ray film with a burned subtitle
- **Description:** the burn ends with the film, has no green bar, and is 10-bit (Andy 2026-12-16). The copy burned in May
  is 1920x1088, 8-bit, and runs 4 minutes past the film's end.
- **Steps:** Transcode, Input F:\Remux, Output F:\rips\af_out2. Select Cloudy with a Chance of Meatballs 2, tick Burn on the
  first subtitle, View Command. Expect: `tpad=stop=-1:stop_mode=clone`, `shortest=1`, `-highbitdepth 1` and
  `hevc_metadata=crop_bottom=8`. Save, run it; No to "Files Already in Completed". Expect: it finishes by itself. Play it:
  no green bar, the subtitles in time, and it ends with the film. Claude checks the size, length, frames and bit depth.
- **Result:** FAILED 2026-12-16: hevc_metadata couldn't read the film's timecodes, which the new decoder passes on;
  an error on every frame, and the Run window froze under them.
- **Remediation:** `-s12m_tc 0` leaves the timecodes out. Tried on parts of the film first: no errors, 1920x1080, 10-bit,
  and the last 190 seconds gave the source's 4547 frames.
- **Rerun steps:** as above; the command also has `-s12m_tc 0`.
- **Rerun result:** FAILED 2026-12-16: it finished by itself with all 136,416 frames, 1920x1080, 10-bit, but the
  subtitles flickered between the current one and the next.
- **Remediation:** the film and the subtitle share one connection to the card (`-init_hw_device cuda=card`, `hwupload`).
  Tried on two minutes first: no flicker, all 84 subtitle changes in their place.
- **Second rerun steps:** as above; Continue to "already exists".
- **Second rerun result:** PASSED 2026-12-16: 5:58 at 381 fps, 1920x1080, 10-bit, the source's length and 136,416 frames. No
  flicker in seven samples of 42 seconds through the film. Subtitles come and go within 5 frames (0.2 s) of the
  source's times; the May copy varies the same way.

### AF-T12 — Burning into H.264 output
- **Description:** the bar is trimmed for H.264 at 1080p, where it is safe (Andy 2026-12-16).
- **Steps:** Transcode, the same folders. Select Green Bar Test, set Output Format to H.264, tick Burn, View Command. Expect:
  h264_nvenc and h264_metadata=crop_bottom=8. Save, run it, play the output. Expect: no green bar. Claude checks the
  size and that the H.264 file is stored as 1088 lines.
- **Result:** PASSED 2026-12-16 (1920x1080, stored as 1088 lines)

## Group AG — The Run window's output (Andy 2026-12-16)

The OUTPUT box takes lines the way Rip's output window does. Test file: F:\rips\af_test\Error Flood Test (2000), 40 minutes of
small video with every second frame damaged.

### AG-T1 — A flood of errors
- **Description:** thousands of error lines don't freeze the window.
- **Steps:** Transcode, Input F:\rips\af_test, Output F:\rips\af_out2. Run Transcode, tick Error Flood Test, Start. While it
  runs: scroll up in OUTPUT, drag the window, then Cancel. Expect: the window answers at once, it stays where it was
  scrolled to, and Cancel stops the run. Start again and let it finish. Expect: errors, a progress line, and the window
  usable throughout. Claude checks the log has every line.
- **Result:** PASSED 2026-12-16

### AG-T2 — Remux and copy output
- **Description:** mkvmerge's and robocopy's progress still updates on one line.
- **Steps:** Remux, the same Input, Output F:\rips\af_out. Select The Lord of the Rings, tick its audio, Save. Run Remux, tick
  it and Wide Test, Start. Expect: as before: one Progress line per file, a blank line between files, "--- Complete ---",
  and a "Moved:" line for each.
- **Result:** PASSED 2026-12-16

### AG-T3 — Verbose logging output
- **Description:** the "Processing..." line.
- **Steps:** Preferences, Logging, tick ffmpeg Verbose Logging. Transcode, Output F:\rips\af_out2, run Error Flood Test. Expect:
  one moving "Processing... [----]" line and no error lines; it goes when the file is done. Untick the setting.
- **Result:** PASSED 2026-12-16

### AG-T4 — The cancel message
- **Description:** it says it is waiting for folder moves only when one is queued or under way (Andy 2026-12-16).
- **Steps:** With AG-T1: Transcode, run Error Flood Test alone and Cancel. Expect: "Job cancelled." and nothing about moves.
- **Result:** PASSED 2026-12-16

## Group AH — ffmpeg 9.1 (Andy 2026-12-16)

Everything above was run on a development build of 2026-04-16. These repeat the main ones on gyan.dev's "release full" 9.1, the
download the README names. The April outputs are in F:\rips\af_out2_april; the old programs are kept renamed in C:\bin.

### AH-T1 — ffmpeg 9.1: four test files
- **Description:** AF-T9 (HDR10), AF-T10 (the DVD that failed), AF-T5 (DVD burn) and AF-T12 (H.264 burn) again.
- **Steps:** Transcode, Input F:\rips\af_test, Output F:\rips\af_out2. Run Transcode, tick HDR Test, DVD Color Test, Burn Test and
  Green Bar Test, Start. Expect: all four finish. Play Burn Test and Green Bar Test. Expect: no green bar, steady subtitles.
  Claude compares the four with April's: size, frames, bit depth, HDR values, color label.
- **Result:** PASSED 2026-12-16 by the files: sizes, frames, bit depth, HDR values and color labels as April's, no green edge
  in the frames checked. The HDR picture is identical, the other three very close (average PSNR 49 to 57 dB)

### AH-T2 — ffmpeg 9.1: a whole Blu-ray burn
- **Description:** AF-T11 again.
- **Steps:** Input F:\Remux, the same Output. Run Cloudy with a Chance of Meatballs 2; No to "Files Already in Completed".
  Expect: it finishes by itself at the film's length. Play it. Expect: no green bar, no jumping subtitles. Claude checks
  the subtitles in samples through the film.
- **Result:** PASSED 2026-12-16. Finished by itself in 6:19 at 360 fps: 136,416 frames, 1:34:49.7, 1920x1080, 10-bit.
  Andy: subtitles solid. The folder's row turned red though the burn worked: see Active Backlog in the reference doc.

## Group AI — Short files and row colors (Andy 2026-12-17)

A transcode with more than a second of frames missing is asked about when the run ends (Keep or Delete), and a folder's row is
colored by how it ended. Test files in F:\rips\ai_test. Run in order: each test uses what the one before left.

### AI-T1 — Row colors and short files
- **Description:** every color, the box, and no false alarm on interlaced files or a cut clip.
- **Steps:** Close the app, rebuild, run. Transcode, Input F:\rips\ai_test, Output F:\rips\ai_out. Run Transcode, leave Color
  Show closed, Select All, Start. No to "Files Already in Completed". Expect, during the run: Color Show opens by itself; no box
  until everything has run. Then two Short File boxes: Short Keep Test, click Keep; Short Test, click Delete. Expect at the end:
  Green: Cut Clip, Good, Half Frames, Interlaced, Season 03. Purple: Season 01, Short Keep Test. Red: Broken Test, Season 02,
  Short Test. Hovering over a purple or red name gives the reason. Claude checks the files and the logs.
- **Result:** FAILED 2026-12-17, the test file's fault: Half Frames came out short, 2,876 of 3,598. The app was right: the output
  has 722 gaps. Cutting the clip with ffmpeg had damaged its timestamps (1,440 frames shared one); the same minute of the source has none.
- **Remediation:** Half Frames Test is now the whole, uncut Harry Saltzman featurette (From Russia With Love, 26:42, 96,076 frames).
- **Changed steps:** Run Transcode, tick Half Frames Test alone, Start. Expect: no box, and green.
- **Rerun result:** PASSED by the files 2026-12-17: 96,076 frames, moved to Completed. The other folders' files and Keep/Delete were
  right in the first run.
- **Changed after it (Andy):** purple meant two unrelated things, so a kept short file is now yellow; COLOR CODE added.
- **Second rerun steps:** Close the app, rebuild, run. Run Transcode, hover over COLOR CODE. Expect: five colors explained. Leave
  Color Show closed, Select All, Start. Continue, then No. Short Keep Test: Keep. Short Test: Delete. Expect: Color Show opens by
  itself. Yellow with black text: Short Keep Test. Purple: Season 01. Red: Broken Test, Season 02, Short Test. Each gives its reason
  on hover.
- **Second rerun result:** PASSED 2026-12-17.
- **Changed after it (Andy):** every file gets its own row, color, hover text and View Log; the folder only a color; good files move
  when another fails; LEGEND, with the check mark; Refresh after a run; checks and colors never on one row. AI-T6 tests that.

### AI-T6 — Files under their folders
- **Description:** what changed after AI-T1. Run it before AI-T2.
- **Steps:** Close the app, rebuild, run. Transcode, Input F:\rips\ai_test, Output F:\rips\ai_out. Run Transcode, leave Color Show
  closed. Hover over LEGEND. Expect: dark, five colors, the check mark. Select All, Start. Continue, then No. Short File boxes: Keep
  for Color Show s04e03 and Short Keep Test, Delete for Short Test. Expect, when done: the button reads Refresh. Open by
  themselves: Color Show, Season 02, Season 04, Broken, Short Keep, Short Test. Closed: Season 01 (purple).
  Season 04 red: e01 and e04 green "Done, source file moved"; e02 red "The file could not be read"; e03 yellow "Only N of 7,200
  frames written". Short Test's file: "Deleted, N of 7,200 frames written". Season 01's file: "Source file not moved by choice".
  No hover on a folder, no check mark on a colored row. Right-click a file, View Log. Expect: its own log opens.
  Claude checks that e01 and e04 are in Completed, e02 and e03 in Input.
- **Result:** PASSED 2026-12-17

### AI-T2 — Refresh, and Cancel adds no color
- **Description:** Refresh lists what is left; a cancelled file gets no color.
- **Steps:** In the same window: Refresh. Expect: no colors, nothing ticked, check marks back on Season 01 and Short Keep Test,
  Season 04 without e01 and e04 (Show individual files), the button reads Start. Tick Short Test, Start, then Cancel within a few
  seconds. Expect: "Job cancelled.", no box, Short Test uncolored, Refresh.
- **Result:** PASSED 2026-12-17. The first try gave a red row and the Short File box: the clip takes 4 seconds and had
  finished before Cancel (its log is as long as a whole run's, 14,122 lines). The next two, cancelled at 3 seconds, were as expected

### AI-T3 — Short file in verbose logging
- **Description:** the count is read in verbose logging too, and Delete leaves an earlier output alone.
- **Steps:** Preferences, Logging, tick ffmpeg Verbose Logging, level warning. Run Transcode, tick Short Keep Test, Start,
  Continue to "already exists". Expect: the box, its Keep line ending "replacing the file already there". Click Delete. Expect: red.
  Claude checks that the copy kept in AI-T6 is untouched. Untick the setting.
- **Result:** PASSED 2026-12-17

### AI-T4 — The move settings
- **Description:** both opt-outs, and colors with nothing moving.
- **Steps:** Input F:\rips\ai_test_prefs, the same Output. Preferences, File Management, tick Disable automatic move of completed
  files when another in the folder fails. Run Transcode, tick Pref Show's Season 01, Start. Expect: e01 green "Done, source file
  not moved", e02 red. Then Preferences: tick Disable automatic move of completed folders. Expect: the other box greys out. Run
  Pref Movie. Expect: green, its file "Done, source file not moved". Untick both. Claude checks that nothing moved.
- **Result:** PASSED 2026-12-17. Changed after it (Andy): greying out the files setting also clears it

### AI-T5 — Purple in Remux
- **Description:** Remux uses the same colors.
- **Steps:** Remux, Input F:\rips\ai_test, Output F:\rips\ai_out_remux. Run Remux, tick Color Show's Season 01, Start, No. Expect:
  purple, its file "Source file not moved by choice". LEGEND has no yellow.
- **Result:** PASSED 2026-12-17. Changed after it (Andy): LEGEND is the same in both modes, yellow marked Transcode only

## Group AJ — More information links (Andy 2026-12-17)

The boxes about a missing or refused lookup key, and the key hint in Preferences, link to the user guide's Lookup Keys page. The page
itself goes up with AF-T4; until then the browser opens its address. Not tested: Find with a saved key the site has since turned
down, which needs settings.json edited by hand; it uses the same box.

### AJ-T1 — Preferences
- **Description:** the hint's link, and the one for a refused key.
- **Steps:** Close the app, rebuild, run. Preferences, Rip. Click the TMDB row, then TheTVDB's. Expect: each hint ends with More
  information; clicking it opens github.com/asheimo/Transcode-Tools/wiki/02c-Lookup-Keys. On the TMDB row: Remove, type abc, Set.
  Expect: "TMDB refused the key, so it was not set." with the link. Cancel Preferences. Open it again. Expect: the key is back.
- **Result:** PASSED 2026-12-17

### AJ-T2 — No lookup source
- **Description:** Find with no source ticked.
- **Steps:** Preferences, Rip, untick both sources, OK. Rip mode, Load Disc on THE_CENTENNIAL, Find. Expect: No Lookup Source, with
  the link. Tick both again.
- **Result:** PASSED 2026-12-17

## Group AK — The 2.0.0 zip (Andy 2026-12-17)

`TranscodeTools-v2.0.0-win-x64.zip`, published from commit 4ef750c. T1 to T4 ran in Windows Sandbox, which has no .NET, Visual
Studio, VLC or Java, with the tools, the backups and copies of the disc records shared in (`F:\rips\release\TranscodeTools.wsb`).

### AK-T1 — Opens on a clean PC
- **Description:** the zip needs nothing installed.
- **Steps:** Extract the zip to the desktop. Start TranscodeTools.exe, then start it again. Expect: the app opens with the right
  theme; the second start says Already Running.
- **Result:** PASSED 2026-12-17

### AK-T2 — Missing tools message
- **Description:** the first folder set with no tools set up.
- **Steps:** Remux, Input C:\Backup. Expect: a box naming mkvmerge and ffprobe. Open Preferences from it and set both paths.
  Expect: the folder is accepted.
- **Result:** PASSED 2026-12-17

### AK-T3 — A DVD plays
- **Description:** VLC and the DVD plugin from the zip.
- **Steps:** Rip, Backup C:\Backup. Load Disc on THE_CENTENNIAL. Expect: the menu comes up, the arrows and Enter work it, and a
  title plays.
- **Result:** PASSED 2026-12-17

### AK-T4 — A Blu-ray plays
- **Description:** Blu-ray menus without and with Java.
- **Steps:** Load Disc on SPYxFAMILY_P1_D1. Expect: it plays. Load Disc on LEGEND OF DRUNKEN MASTER. Expect: a box saying its
  menus need Java.
- **Result:** PASSED 2026-12-17

### AK-T5 — A transcode on Reliant
- **Description:** the release build on a real GPU, which the Sandbox doesn't have.
- **Steps:** Extract the zip to F:\rips\release_test and run one short transcode from there. Expect: a green row.
- **Result:** PASSED 2026-12-17

## Group AL — Backup by drive letter (Andy 2026-12-18)

A backup is one `makemkvcon -r --noscan backup --decrypt ... disc:N <iso>` run. N comes from MakeMKV's drive map, read in the
background with `--noscan` when Rip mode first sees the drives (at app start) and again when a drive is added or removed. Before,
each backup ran `info disc:9999` without `--noscan` first. Every makemkvcon start without `--noscan` reads the disc in every drive
(measured 2026-12-17, MakeMKV 2.1.0); that is thought, not proven, to be why E: sat seeking while D: backed up. Run in the
Backup folder used for the real discs.

### AL-T1 — DVD
- **Description:** a DVD backs up with the one run.
- **Steps:** Close the app, rebuild, run. Rip, back up a DVD. Expect: it backs up; backup.log shows one command, with
  `--noscan` and `dev:` and the drive letter, and no "is MakeMKV disc:" line; Load Disc plays it.
- **Result:** FAILED 2026-12-18 (run on a Blu-ray, MARVEL_STUDIOS_THUNDERBOLTS, D:). MakeMKV 2.1.0 refused the source: "Backup
  source must start with "disc:"", exit code 10. `dev:` works for `info`, not for `backup`. The same run, with `--noscan`, still
  listed every drive with its index and letter (DRV:1 ... "D:") and left both labels blank: it listed the drives without
  reading their discs.
- **Remediation:** `backup` takes only `disc:N`, so the index is needed. Andy, 2026-12-18: the drive map is read once at app start in
  the background (nothing waits on it but Backup), with `--noscan`, and again when the drive letters change; the backup runs
  `--noscan backup ... disc:N`. Built 2026-12-18 (MakeMkv.cs, drive map).
- **Changed steps:** Close the app, rebuild, run. Rip, back up a DVD. Expect: it backs up; backup.log shows "D: is MakeMKV disc:N"
  and one command, `--noscan` and `disc:N`; Load Disc plays it.
- **Rerun result:** PASSED 2026-12-18. THE_CENTENNIAL (E:, disc:0) 8,191,080,448 bytes; THE_CENTENNIAL_D2 (D:, disc:1)
  8,096,065,536 bytes; each log has the one `--noscan ... disc:N` command. Andy closed the bug on the backups completing; Load
  Disc was not run on them.

### AL-T2 — Blu-ray
- **Description:** a Blu-ray backs up with the one run (MakeMKV writes it as a BDMV folder).
- **Steps:** Back up a Blu-ray. Expect: as AL-T1's changed steps.
- **Result:** PASSED 2026-12-18. STAR TREK PICARD S1 D1 (E:) 47,934,355,911 bytes, the same as with the old code on 2026-12-17;
  S1 D2 (D:) 49,436,324,403; S1 D3 (E:) 47,643,028,443.

### AL-T3 — Two drives at once
- **Description:** a backup started on a second drive while the first is backing up, in both orders (Andy, 2026-12-18); the
  test of the cause. Run with a DVD in one drive and a Blu-ray in the other, it covers AL-T1 and AL-T2 as well.
- **Steps:** (a) Start a backup on D:. While it runs, start one on E:. (b) Then the other way round: E: first, D: while it runs.
  Expect, each time: the second drive starts backing up and its row shows progress without a long wait; the first keeps going;
  both finish and both play.
- **Result:** run (a), 2026-12-18: E: (STAR TREK PICARD S1 D1, Blu-ray, disc:0) started 38 s after D: with no wait and backed
  up, 47,934,355,911 bytes, the same as on 2026-12-17. D: (DISNEYANIMCOLLECTION_VOL7, DVD, disc:1) failed past 75%: the drive
  refused a read ("Scsi error - ILLEGAL REQUEST:INVALID FIELD IN CDB"), long after E: started. Andy judged it unrelated to the
  change; run again with a different DVD. On 2026-12-17 the old code's E: backup stalled three times on `info disc:9999` while
  D: backed up (cancelled each time).
  Later runs, each DVD beside a Blu-ray: 11:39 D: Picard D2 then 11:40 E: THE_CENTENNIAL; 12:41 D: THE_CENTENNIAL_D2 then 12:43 E:
  Picard D3. Every second drive started with no wait, all four finished. PASSED 2026-12-18 with D: started first; E: first
  was not run.
- **Not this change:** two Disney DVDs failed with the new command, beside a Blu-ray or alone: DISNEYANIMCOLLECTION_VOL7 (drive
  refused a read past 75%) and Muppets_LettersToSanta_USA_DES (never started copying, 0 bytes, twice, the second time with
  nothing else running). Both show many "BUP offset" warnings (10, 12 per run; THE_CENTENNIAL 0), which fits Disney's structure
  protection. Left open (Andy): back them up with MakeMKV's own window to see whether they fail without the app.

### AL-T4 — A drive added
- **Description:** MakeMKV's indexes can shift when a drive comes or goes, so the map is read again when the drive letters change.
  Needs a USB optical drive; left untested without one.
- **Steps:** With the app open in Rip mode, plug in a USB optical drive with a disc. Expect: it joins the drive list. Back up all
  three drives at once, starting them in different orders (Andy, 2026-12-18). Expect: each backup.log names its drive's letter
  with an index; every drive starts without a long wait, and all finish and play.
- **Result:** PASSED 2026-12-18. A USB drive (PLDS DS-8A5SH) plugged in while D: and E: were backing up showed as J:; backup.log
  "J: is MakeMKV disc:2", matching MakeMKV's own list, D: and E: still 1 and 0. THE_CENTENNIAL_D3 7,982,153,728 bytes with the
  other two running. MakeMKV warned the drive's region doesn't match the disc and worked around it.

## Group AM — DVD return-to-menu jump (Andy 2026-12-18)

A DVD title that starts after Enter is jumped to 1 s before its end, so the disc's own commands return to the menu. Measured
2026-12-17 on the Looney Tunes Golden Collection discs: the disc sometimes ignores the jump and plays on from the start, not tied
to a title (disc 1 title 3 worked 2 of 2, disc 2 title 3 failed 2 of 2). Now half a second after each jump the position is read
and logged; in the first half of the title the jump was ignored and is sent again, up to 3 jumps; then the disc is sent to its
menu (Andy, 2026-12-18), which is its main menu, not the one picked from. All DVDs.

### AM-T1 — The jump takes
- **Description:** a jump that works is checked once and left alone.
- **Steps:** Close the app, rebuild, run. Load Disc on a DVD, pick a title. Expect: back on its menu as before, the Played box;
  player.log has "skipping to", then "at ... : the jump took" (or the menu line first, when the disc was back within half a
  second, and no check line).
- **Result:** PASSED 2026-12-18 (Looney Tunes Golden Collection discs 1 and 2). Found on the way, not yet discussed: on titles of
  more than one chapter the jump can land short and the title plays on, while the check calls it taken (disc 1 title 23, 4 ch:
  at 11:04 of 12:13; title 34, 2 ch: at 5:51 of 10:01; disc 2 title 23, 4 ch: "at 17:44 of 11:47"); each was ended with M.

### AM-T2 — An ignored jump is sent again
- **Description:** the case found on Looney Tunes Golden Collection disc 2, title 3.
- **Steps:** Load Disc on Looney Tunes Golden Collection disc 2, pick title 3 a few times (disc 1's title 32 too). Expect: each
  time back on the menu within a few seconds, never the cartoon playing through; where a jump was ignored, player.log has "the
  jump was ignored, sending it again" with the position, then "(try 2 of 3)".
- **Result:** FAILED 2026-12-18. 12 picks had the first jump ignored (disc 1 titles 2, 17, 20, 28, 30, 32; disc 2 titles 6, 17 three
  times, 18, 19); in none did a second or third jump take. The position read 0.0 or 0.5 s at every check, about 1.6 s across the
  three, so the title wasn't moving forward. Every one came back by the menu command (AM-T3), so no cartoon played through.
  It landed on the menu the title was picked from (Andy).
- **Remediation:** Andy, 2026-12-18: the resends never worked, so they are dropped; an ignored jump goes straight to the menu
  command.
- **Changed steps:** Close the app, rebuild, run. Pick titles on Looney Tunes Golden Collection discs 1 and 2 as before. Expect: an
  ignored jump logs "the jump was ignored, sending the disc to its menu" once, with no "try 2 of 3", and the disc is back on the
  menu it was picked from with the Played box.
- **Rerun result:** PASSED 2026-12-18 (disc 1, 26 picks): 10 jumps ignored (title 20 three times, 30 three times, 2, 17, 29, 32),
  each logged once and back on the menu 0 to 0.15 s after the menu command, with no M. Title 29 was ignored this time (it took
  earlier), so it isn't tied to a title. The only titles that needed M were 23 and 34 (item 3).

### AM-T3 — The menu command
- **Description:** three ignored jumps send the disc to its main menu. It can't be made to happen on demand; it passes the first
  time player.log shows "ignored 3 times, sending the disc to its menu" followed by the disc on its main menu and the Played box.
- **Steps:** None of their own; watch player.log during AM-T2 and later use.
- **Result:** PASSED 2026-12-18: 12 of 12, each back on the menu within about 0.2 s of the command, with the Played box.

### AM-T4 — Judged by the return to the menu
- **Description:** on titles made of other titles (Looney Tunes disc 1 title 23 = 17+18+19, title 34 = 29+30) the jump lands
  short or in another title's cartoon (34 played title 31's), while VLC reports a position in the title's second half, so the
  position check called it taken (found in AM-T1). Andy, 2026-12-18: judge the jump by whether the disc is back on its menu
  within 2 s, otherwise the menu command; VLC's position only goes in the log. Since AM-T6 the wait is 5 s (the 3 s left to
  play and 2 s).
- **Steps:** Close the app, rebuild, run. Load Disc on Looney Tunes Golden Collection disc 1. Pick title 34, then 23, then a few
  ignored-before titles (20, 30, 2). Expect: each back on the menu it was picked from within about 2 s, with no M, and the Played
  box; player.log has "not back on the menu 2 s after the jump (VLC reports chapter ...)". Pick a few titles whose jump works
  (27, 29, 31). Expect: back on the menu as before, with no such line.
- **Result:** Not triggered yet: with the jump aimed earlier (AM-T5, AM-T6) every title came back by itself, so the wait never
  ran out. Like AM-T3, it passes the first time player.log shows "not back on the menu" followed by the disc on its menu.

### AM-T5 — 5 s before the end (experiment)
- **Description:** Andy, 2026-12-18: VLC's length runs past MakeMKV's on every title whose jump failed (0.80-0.87 s on the
  ignored ones, 1.7-3.0 s on 23 and 34; 0.00-0.33 s on titles never ignored), so a jump 1 s before VLC's end can land at or past
  where the video ends. The jump now aims 5 s before VLC's end; the menu command waits 7 s; player.log gives how long each title
  took to end after the jump. Run together with AM-T4.
- **Steps:** Close the app, rebuild, run. Looney Tunes Golden Collection disc 1: titles 34, 23, 20, 30, 2, 17, 32, then 27, 31, 3.
  Expect, if the idea holds: each title plays its last few seconds and returns to its menu by itself, player.log "ended ... s
  after the jump" at about 5 s, and no "not back on the menu" line.
- **Result:** PASSED 2026-12-18 (titles 34, 23, 20, 29, 30): each returned by itself 3.8-4.4 s after the jump, no menu command.
  Frames read from the ISO: every title ends with the copyright card and then about 2 s of pure black (11 titles: 1.9-2.4 s;
  title 31 4.3 s); the 1 s jump landed in that black. Title 34's second part is title 30's own stretch of disc, so overshooting
  its end ran into title 31's cartoon, stored next.

### AM-T6 — 3 s before the end (experiment)
- **Description:** Andy, 2026-12-18: 3 s before VLC's end, about 1 s ahead of the black, on the copyright card; the menu command
  waits 5 s.
- **Steps:** Close the app, rebuild, run. Looney Tunes Golden Collection disc 1: titles 34, 23, 20, 30, 2, 17, 32, then 27, 31, 3.
  Expect: each ends by itself, player.log "ended ... s after the jump" at about 2 s, and no "not back on the menu" line.
- **Result:** PASSED 2026-12-18 (titles 34, 23, 20, 30, 2, 17): each ended by itself 1.8-2.1 s after the jump; no menu command,
  no M.

### AM-T7 — A title the disc starts after the pick
- **Description:** Andy, 2026-12-19: on Looney Tunes Golden Collection disc 3, title 15 (the last cartoon) and title 1 (the Play
  All) go on to title 24, a 32 s clip, before the menu; the pick came out as two titles ("played: 15,24"), so title 15's row
  wasn't selected. Once the pick has a played title, a title the disc starts before the menu is skipped and left out of what was
  played. All DVDs.
- **Steps:** Close the app, rebuild, run. Load Disc on Looney Tunes Golden Collection disc 3, pick title 15. Expect: about a second
  of title 24 shows, then back on the menu; the Played box lists title 15 only and its row is selected; player.log has "title 24
  started by the disc after title 15, skipped, not part of the pick" and "played: 15". Pick a few other cartoons (2, 8, 14).
  Expect: as before, with no such line.
- **Result:** PASSED 2026-12-19 (title 15, then 17, 18, 19, 20, 26, 27, 4). Also seen on disc 4 the same night: title 15 goes on
  to title 24 (32 s) there too; logged as started by the disc, "played: 15", the right row selected.

## Group AN — Blu-ray chapter check, a playlist with no count (Andy 2026-12-20)

MARVEL_STUDIOS_THUNDERBOLTS has never loaded: the info stage stopped at "mkvmerge gave no chapter count for 01129.mpls (exit 0)"
(12-17, 12-18, 12-20). MEASURED with mkvmerge v97.0: 01129.mpls, a 1 s parental-warning clip with one mark, is read cleanly (no
errors, no warnings, its HEVC track listed) with playlist_chapters left out; 00802.mpls, a 5 s clip laid out the same, gives 1.
Now a playlist mkvmerge reads cleanly with no count has 0 chapters, so MakeMKV's 1 passes as its extra end chapter; a read
mkvmerge reports errors for still fails, with mkvmerge's own error text from its JSON in the message. All Blu-rays.

### AN-T1 — Thunderbolts loads
- **Description:** the disc that found it.
- **Steps:** Close the app, rebuild, run. Load Disc on MARVEL_STUDIOS_THUNDERBOLTS. Expect: the disc loads with its titles listed;
  info.log's chapter check has "title 7 01129.mpls: MakeMKV 1, mkvmerge 0 (MakeMKV's extra end chapter)", titles 1–6 as before,
  and no "Failed" line.
- **Result:** PASSED 2026-12-20 (title 7 logged as MakeMKV's extra end chapter; 367 titles, 366 passed; the disc loaded).

### AN-T2 — A title that failed the check shows amber
- **Description:** Andy, 2026-12-20: title 177 on MARVEL_STUDIOS_THUNDERBOLTS failed the chapter check (01627.mpls: MakeMKV 2,
  mkvmerge 251), and the only signs were the row's tooltip and a refused rip. Now a title that failed the info run's check has an
  amber # cell (dark number) from the start; the reason stays in the tooltip. Green (ripped) and red (rip failed) are unchanged.
  All discs.
- **Steps:** Close the app; both Thunderbolts discs' records are cleared so their info runs again. Rebuild, run. Load Disc on
  MARVEL_STUDIOS_THUNDERBOLTS. Expect: title 177's # cell is amber; hovering it shows "chapter mismatch: 01627.mpls has 251,
  MakeMKV says 2"; no other title is amber (info.log: 366 of 367 passed). Load Disc on MARVEL_STUDIOS_THUNDERBOLTS_HD. Expect:
  amber on exactly the titles info.log lists as MISMATCH, if any.
- **Result:** PASSED 2026-12-20. Non-HD: title 177 amber. HD: title 1 amber and nothing else (its one MISMATCH, 00149.mpls:
  MakeMKV 2, mkvmerge 301). Both are 2:01 main-menu loops; both discs' 2:06:49 main feature passed.

### AN-T3 — Info finishes with MakeMKV's Java left running
- **Description:** MARVEL_STUDIOS_THUNDERBOLTS_HD's info step sat on "running MakeMKV info" (12-20, twice): MakeMKV had exited,
  but the java.exe it started stayed running and held its output open, and the app waited for the output to close with no
  limit; ending java.exe let it go on. Now a MakeMKV run ends when makemkvcon exits; its output gets 5 s to finish, and if it is
  still held open the log says so and the run goes on. All command-line MakeMKV runs (info, backup, drive map).
- **Steps:** With AN-T2's relaunch (record cleared), before Load Disc end any leftover java.exe. Load Disc on
  MARVEL_STUDIOS_THUNDERBOLTS_HD and leave java.exe alone. Expect: about 5 s after the listing ends the row moves on to
  "checking chapters" and the disc loads; info.log has "MakeMKV exited; its output was still held open 5 s later ..." just
  before "Chapter check (mkvmerge)". Load Disc on MARVEL_STUDIOS_THUNDERBOLTS. Expect: loads as in AN-T1, with no such line.
- **Result:** PASSED 2026-12-20. HD info.log has the held-open line and the disc loaded (329 titles, 328 passed); the non-HD
  run has no such line. The java.exe from the HD run stays running afterwards, as designed (the app no longer waits on it).

### AN-T4 — Blu-ray start-up ends at the menu
- **Description:** on MARVEL_STUDIOS_THUNDERBOLTS_HD (12-20) the disc blocked every start-up menu call, so start-up kept asking
  after its menu 00149 was seen to loop; the call sent when the first extra (01123) started was accepted and sent the disc back to
  the menu. Now a playlist seen to loop ends start-up ("start-up: playlist N is the menu, no more asking"). All Blu-rays.
- **Steps:** Close the app, rebuild, run. Load Disc on MARVEL_STUDIOS_THUNDERBOLTS_HD; at the main menu go to the extras and
  play the first one. Expect: player.log has "playlist 00149 loops after its end ... taken as a menu" followed by "start-up:
  playlist 00149 is the menu, no more asking", and no "start-up: asking for the top menu" after it; the extra starts playing
  instead of going back to the menu. (It is still not picked: that is the content-rule issue, not this fix.) Then Load Disc on a
  Picard disc and pick an episode. Expect: start-up and the pick as before.
- **Result:** PASSED 2026-12-20. HD: 00149 taken as the menu at 19:52:13, start-up ended there, 01123 played (not picked: the
  content rule). Found: on Picard S1 D1 an S press on the 00006 logos was read as a loop ("seek or play mark"), so 00006 was
  taken as the menu and start-up ended there; the menu 00009 came next anyway, so nothing went wrong this time.

### AN-T5 — A Blu-ray extra that blocks time search is picked
- **Description:** MARVEL_STUDIOS_THUNDERBOLTS_HD: only 7 of 333 playlists allow time search and every extra blocks it, so the
  player called the extras non-content and never picked one. Now, after Enter, a playlist that blocks time search is held as the
  pick when it is one of the record's checked titles, isn't the menu the Enter was pressed on, hasn't been seen to loop and has no
  menu graphics (the longest one if several play). It is not skipped; once the disc is back on a menu it is reported as the pick.
  Playlists that allow time search are picked as before. All Blu-rays.
- **Steps:** Close the app, rebuild, run. Load Disc on MARVEL_STUDIOS_THUNDERBOLTS_HD. From the extras, play the first extra (title
  96, 9:13); press S, or let it play out. Expect: player.log has "playlist 01123 blocks time search but is a checked title: held
  as the pick", then on the return to 00149 "back on the menu, picked: title N, playlist 01123"; the Played box shows playlist
  01123 -> title 96 and title 96's row is selected. Play two more extras (01617 -> title 321, 01618 -> title 322). Expect: each
  picked the same way. Pick the movie. Expect: picked and skipped as before (playlist 00800, title 2). Then on a Picard disc
  and a SPYxFAMILY disc pick two episodes each. Expect: picks and skips as before, no "held as the pick" lines.
- **Result:** PASSED 2026-12-20. HD: 01123 -> title 96, 01617 -> title 321, 01618 -> title 322 (each held, S pressed, picked on
  the return to 00149); the movie 00800 -> title 2 as before. Picard and SPYxFAMILY as before. Extras play until S (by design).

### AN-T6 — A held pick is skipped like every other pick
- **Description:** Andy, 2026-12-20, after AN-T5: a held pick was left to play until S, unlike every other pick. Now it is skipped
  as soon as it is held, with the skip used for playlists that block time search (jump to 1 s before the end, watched for the
  disc pushing it back, retried once, then left to play). All Blu-rays.
- **Steps:** Close the app, rebuild, run. Load Disc on MARVEL_STUDIOS_THUNDERBOLTS_HD. Play the first three extras without
  pressing S. Expect: each jumps near its end by itself and the disc goes back to the menu; player.log has "held pick: skipping
  playlist 01123 (held as the pick) to ..., try 1" and "back on the menu, picked: ... playlist 01123", the Played box and row as
  in AN-T5 (titles 96, 321, 322). Pick the movie. Expect: as before (00800, title 2). Then pick two episodes each on a Picard and a
  SPYxFAMILY disc. Expect: as before.
- **Result:** PASSED 2026-12-20. HD: 01123, 01617, 01618 each held, skipped by itself ("held pick: skipping ... try 1") and
  picked on the return (titles 96, 321, 322); the movie was not picked again in this run (AN-T5 covers it). Picard S1 D2: 3 picks
  (titles 4, 5, 10) and SPYxFAMILY P1 D2: 4 picks (titles 3, 5, 7, 20), all as before, no held lines.

## Group AO — VLC's own video window restarted into the player (Andy 2026-12-22)

101_DALMATIANS_DE (Rip, 2026-12-22): after the language pick the picture opened in a window of its own, "VLC (Direct3D11 output)",
which X, close and Task Manager can't close; only Stop. MEASURED in vlc.log: at the pick, VLC's Blu-ray code shows a stand-in
picture ("Start background") that takes the player's window while the disc's video restarts; when the video asks for the window
the stand-in still has it ("HWND ... is busy"), so VLC gives the video a top-level window. 4 of 7 picks that day; the stand-in
gone about 1 s later ("Stop background"), the video left in its own window. One player throughout: each Load opens one input,
after the previous disc had stopped. Moving VLC's window into the player was tried and failed: VLC kept sizing it as a framed
window and it grew to 65535x65535, black (12:36). Closing it does nothing: VLC ignores the close (12:50). PROBE (a temporary V
key, 13:06): turning the video track off and on once the stand-in had gone brought the picture back into the player, the disc
left where it was. Built (Andy, to start with): the Rip player notices a top-level VLC video window, waits up to 5 s for the
player's window to have no VLC window in it, then turns the video track off and on; at most 3 restarts per Load Disc. The
first run (13:15) worked, the pop-out on screen for about 1 s; Andy then had VLC's window hidden while it waits, and shown again
when the picture is left in it. A restart on a still drops the still's frame: black until the next playlist (5 s, 13:15). Rip
player only: the stand-in comes from VLC's Blu-ray code, and the Play window plays files only. Each mode runs on its own:
leaving Remux closes the Play window, as leaving Rip already stops the Rip player.

### AO-T1 — A popped-out picture comes back by itself
- **Description:** the disc that found it. The pop-out may not happen on every load; a load with no pop-out shows only that
  nothing broke.
- **Steps:** Close the app, rebuild, run. Load Disc on 101_DALMATIANS_DE and choose the language at its language screen. Stop,
  then load and choose again, until player.log has "VLC opened its own video window: hidden, waiting for the player's window".
  Expect: no separate "VLC (Direct3D11 output)" window on screen (at most a flicker); the player black for about 1 s, then
  black while the start-up still plays (about 5 s), then the disc's next picture in the player; player.log has, after the
  waiting line, "player's window free after N ms: video restarted (track 4113, restart 1 of 3)". vlc.log shows nothing new
  from the hide (no window state or resize events at the hiding line's time).
- **Result:** PASSED 2026-12-22 (Andy accepted the fix). Three races (13:27:01, 13:27:27, 13:28:12), each restarted about
  1,010 ms after it was seen (restart 1 of 3 each time), the picture back in the player; the window flashed before it was
  hidden (Known Issues).

### AO-T2 — The disc stays where it was
- **Description:** the restart rebuilds only the picture; the disc's program is not told.
- **Steps:** On AO-T1's restart, watch the disc. Expect: it carries on from where it was (it does not go back to the language
  screen or the intro); player.log shows no title or playlist change caused by the restart. Then pick a title. Expect: picked
  as before.
- **Result:** PASSED 2026-12-22. On all three restarts (13:27:01, 13:27:27, 13:28:12) the disc carried on as if the
  pop-out hadn't happened (Andy); player.log shows no title or playlist change from any restart.

### AO-T5 — A picture left in VLC's window is shown again
- **Description:** if the player's window stays busy past 5 s, or no video track is playing when it frees, the picture stays
  in VLC's own window, and the hidden window is shown again, so there is still a picture. Can't be made to happen on demand:
  checked by reading the code (DiscPlayer.RestartStrayVideoAsync), and passed if it is ever seen.
- **Steps:** Read RestartStrayVideoAsync. Expect: each path that leaves the picture in VLC's window after hiding it shows the
  window again and logs "shown again". If player.log ever has "still busy after 5 s" or "nothing restarted", expect the window
  on screen with its picture.
- **Result:** PENDING

### AO-T3 — Leaving Remux closes the Play window
- **Description:** each mode runs on its own (Andy, 2026-12-22).
- **Steps:** In Remux, select a file and press Play; let it play. Switch to Rip. Expect: the Play window closes. Switch back to
  Remux and Play the same file. Expect: it opens and plays. Then Play again, switch to Transcode. Expect: the Play window closes.
- **Result:** PASSED 2026-12-30

### AO-T4 — Both players as before
- **Description:** the Rip player watches for VLC's own window while it runs; nothing else should change.
- **Steps:** In Remux, Play a file: seek, change audio and subtitle tracks, change the volume, close with Esc. Expect: as before.
  In Rip, Load Disc on a Blu-ray (BLUES_BROTHERS_DOM) and a DVD; pick a title on each; Stop. Expect: picks as before; any
  "VLC opened its own video window" line is followed by a restart, as in AO-T1. Close the app with a disc loaded. Expect: it closes as before (I-T1).
- **Result:** PASSED 2026-12-30

## Group AP — A playlist that plays a checked clip title (Andy 2026-12-22)

101_DALMATIANS_DE: the first bonus feature played through unless S was pressed. MEASURED: the menu plays 00200 (clip 00301,
106.1 s, then clip 00007, 0.3 s); MakeMKV doesn't list 00200, it lists clip 00301 as title 78, which the info check checks against
00404 (clip 00301 alone). 00200 wasn't a checked title, so it was left to play as non-content. Now a playlist counts as a checked
one-clip playlist when it plays that clip once, the clip is its longest item, makes up at least 95% of it (Andy chose rule (a)
over 50%: "not a great choice either way"), and is the same part of the clip (length within 0.1 s; 101_DALMATIANS_DE 00211-00216
play parts of clip 00305 and must not count as 00210). Over the 21 Blu-ray backups (clip_playlists.py, then the rule run on them)
three playlists match: 101_DALMATIANS_DE 00200 (as 00404) and 00011 (as 00006), JUNGLE_BOOK_DIAMOND_EDITION 00011 (as 00005). A
match is held and skipped like any checked title (AN-T5), and its pick reported under the checked playlist. Features after a
lead-in of 18 s or more (101_DALMATIANS_DE 00271/00274/00278, HOWARDTHEDUCK 00306) still play through.

### AP-T1 — 101 Dalmatians' first bonus feature is picked
- **Description:** the playlist that found it.
- **Steps:** Close the app, rebuild, run. Load Disc on 101_DALMATIANS_DE. Expect: player.log has, after "decoded N playlists",
  "playlist 00200 plays 00404's clip 00301 (106.1 of 106.4 s): counts as 00404", the same for 00011 (as 00006), and no line for
  00211-00216. Pick the first bonus feature without pressing S. Expect: "playlist 00200 blocks time search but is a checked
  title: held as the pick (as 00404)", a skip, and on the return to the menu "back on the menu, picked: ... playlist 00200"; the
  Played box shows playlist 00404 -> title 78 and title 78's row is selected.
- **Result:** PASSED 2026-12-22. Open logged 00011 (as 00006) and 00200 (as 00404), nothing for 00211-00216; the bonus
  feature, picked twice (18:56:48, 18:57:26), was held as the pick (as 00404), skipped, and picked on the return; Played box
  playlist 00404 -> title 78.

### AP-T2 — 101 Dalmatians' start-up after the language pick
- **Description:** 00011 (13.3 s, after the language pick) now counts as title 52 (00006, unnamed): it is held and skipped.
- **Steps:** Load Disc on 101_DALMATIANS_DE and choose the language. Expect: "playlist 00011 blocks time search but is a checked
  title: held as the pick (as 00006)" and a skip, so its 13 s is cut; the disc goes on to its menu as before (00050, 00020). Note
  what the Played box shows when the menu is reached (title 52, or nothing) for Andy to judge.
- **Result:** PASSED 2026-12-22. 18:56:16 00011 held (as 00006) and skipped, the next playlist 1.25 s later; Andy saw
  little but the menu loading (slow on this disc). The Played box showed nothing at the menu: 00020 is not a menu the app
  knows then (not the Enter's playlist, not yet seen to loop, no menu graphics). Found: 00011 stayed held until the next
  pick, which replaced it only by being longer (raised with Andy).
  Superseded by AR (2026-12-22): nothing is held while start-up asks, so 00011 now plays its 13 s again.

### AP-T3 — Picks as before
- **Description:** only playlists that match a checked clip are affected.
- **Steps:** Load Disc on MARVEL_STUDIOS_THUNDERBOLTS_HD and play the first three extras. Expect: as AN-T6 (01123 -> title 96,
  01617 -> 321, 01618 -> 322). Load Disc on BLUES_BROTHERS_DOM and pick the movie. Expect: as before (00800). Neither disc logs a
  "counts as" line.
- **Result:** PASSED 2026-12-22 (from the logs, 19:21-19:23). THUNDERBOLTS_HD: 01123 -> title 96, 01617 -> 321, 01618 -> 322,
  each held and skipped. BLUES_BROTHERS_DOM: the movie picked as 00800 (title 15), "match: 00800 or 00804" as at 10:32 that
  morning, before this change. No "counts as" line on either disc.

## Group AQ — The disc's own program fails (Andy 2026-12-22)

BLUESBROTHERS_UPK1: after picking the movie the player hung until M. MEASURED in bd_debug.log (19:26): the pick's skip reached
the end of 00800 ("End of title", END_OF_PLAYLIST,800); the disc's Java program, handling the end of media, threw
"java.lang.NullPointerException: Cannot read field "width" because "vd" is null" (libbluray's VideoControl.setClipRegion), then
"Application exception", and did nothing more; vlc.log silent 19:26:14-19:26:31; M at 19:26:34 took the disc to its menu. The
same at 10:25 that morning, before the day's changes. In the saved bd_debug.logs "Application exception" appears only on this
disc. Not known: whether the 1 s skip causes it (a skip to 60 s before the end was offered as a probe; not run). Andy: on every
Application exception the player sends the disc to its top menu, as M does, once per Enter or Load, and shows a box (more
serious than the failures the rows show: the player stops with nothing on screen saying why). libbluray writes each line of the
disc's Java output twice, so a second exception line while the first is handled is the same failure.

### AQ-T1 — Blues Brothers UHD's movie goes back to the menu by itself
- **Description:** the disc that found it.
- **Steps:** Close the app, rebuild, run. Load Disc on BLUESBROTHERS_UPK1, pick the movie and press nothing. Expect: within about
  2 s of the skip the disc is on its menu; player.log has "the disc's program failed (Application exception:
  java.lang.NullPointerException: ...): asking for its top menu", "top menu", "back on the menu, picked: title 1, playlist
  00800" and "menu call after the program failed: not blocked by the disc"; the Played box (00800 -> title 29) and then one
  box "The disc's own program failed (an application exception), so the app sent the disc back to its main menu." with the
  exception and where the logs are.
- **Result:** PASSED 2026-12-22 (Andy; log 19:47). 19:47:44.137 "the disc's program failed (Application exception:
  java.lang.NullPointerException: Cannot read field "width" because "vd" is null): asking for its top menu", back on the menu
  28 ms later (picked: title 1, playlist 00800), 19:47:45.637 "not blocked by the disc"; one failure line for the doubled log.

### AQ-T2 — Other discs as before
- **Description:** only a failing disc program is acted on.
- **Steps:** Pick the first three extras on MARVEL_STUDIOS_THUNDERBOLTS_HD, the first bonus feature on 101_DALMATIANS_DE and the
  movie on BLUES_BROTHERS_DOM. Expect: picks as before (AN-T6, AP-T1, AP-T3), no "program failed" line and no box.
- **Result:** PASSED 2026-12-22. THUNDERBOLTS_HD 19:48 (01123, 01617, 01618), 101_DALMATIANS_DE 19:49 (00200), BLUES_BROTHERS_DOM
  19:51 (00800, ambiguous with 00804 as before): picks as before, no "program failed" line, no box.

### AQ-T3 — A blocked call, and a second failure
- **Description:** if the disc blocks the menu call the box says so and to Stop and load again; a failure after the disc was
  sent to its menu, before the next Enter, is not sent again and gets one box. Can't be made to happen on demand: checked by
  reading DiscPlayer.ReturnAfterFailureAsync and RipView.OnDiscProgramFailed, and passed if seen.
- **Steps:** Read the two methods. Expect: blocked -> "the disc blocked the menu call ..." and the box's Stop-and-load text;
  repeated -> "failed again ... not sent to its menu again", one box per failure run, none after the first.
- **Result:** PENDING

## Group AR — Held pick: not during start-up, and content is never a menu (Andy 2026-12-22)

G51_61173 (both also at 10:35 that morning, from the 12-20 held pick, AN): (1) on first load a Played box showed "Playlist
00006 -> title 4": the Enter on the language screen (00030, menu graphics) was followed by 00006 (13 s, checked title 4), held
and skipped while start-up still asked for the top menu, then reported when the main menu 00003 (menu graphics) came up. (2) the
movie returned the wrong title: 00029 (23 s, checked title 28) played first and was held, then the movie 00002 (2:39:57, time
search allowed) started; it has menu graphics (its pop-up menu), so it was taken as a menu, 00029 was reported (title 28) and the
movie played on until M. MEASURED over every player.log: of 45 reported held picks, the only ones made while start-up was
asking were G51's 00006 (2), and the only ones reported on a content playlist were G51's 00029 on 00002 (3). Now nothing is held
while start-up asks, and a playlist that allows time search is never taken as a menu (it takes the pick, as content always
has). Andy chose to let 101_DALMATIANS_DE's 00011 play its 13 s again rather than skip it without holding it. A refactor of the
Blu-ray pick rules is to come last, from a written list of every rule and a replay of the saved logs (Andy, 2026-12-22).

### AR-T1 — G51's first load shows no Played box
- **Description:** the start-up case.
- **Steps:** Close the app, rebuild, run. Load Disc on G51_61173 and choose at the language screen. Expect: player.log has no
  "held as the pick" before "no more asking", and no Played box when the main menu comes up.
- **Result:** PASSED 2026-12-22. G51 20:04:59: nothing held before "no more asking" (20:05:10), no Played box at the menu.

### AR-T2 — G51's movie is the pick
- **Description:** the content case.
- **Steps:** From the main menu pick the movie. Expect: "playlist 00029 ... held as the pick", then on 00002 "playlist 00029 no
  longer held: 00002 allows time search", "playlist 00002 is the pick", a skip, and back on the menu "picked: ... playlist
  00002"; the Played box shows 00002 -> title 1 (2:39:57).
- **Result:** PASSED 2026-12-22. 20:06:45 00029 held, 20:06:48 "no longer held: 00002 allows time search", 00002 the pick;
  Played box 00002 -> title 1 2:39:57.

### AR-T3 — Other held picks as before
- **Description:** only G51's cases should change.
- **Steps:** Pick the first three extras on MARVEL_STUDIOS_THUNDERBOLTS_HD and the first bonus feature on 101_DALMATIANS_DE.
  Expect: as AN-T6 and AP-T1. On 101_DALMATIANS_DE, after the language pick 00011 is left to play (not held) and no Played box
  comes up at the menu.
- **Result:** PASSED 2026-12-22. THUNDERBOLTS_HD 20:07 (01123, 01617, 01618); 101_DALMATIANS_DE 20:08 and 20:10: 00011 left to
  play, the bonus feature picked as 00200; no box at the menu.

## Group AS — DVD titles with more than one angle (Andy 2026-12-22)

TOY_STORY_5_DISC2: the info stage failed on every run since 12-21 with "MakeMKV lists title 1 more than once." MEASURED in
info.log: "Angle #2 was added for title #1"; rows 0 and 1 both come from title 1 (field 24), both 1:41:06, 37 chapters, 4.6 GB,
field 15 angle 1 and 2, their cell lists differing in alternate cells. No other disc record has a title with more than one angle.
Plex can't switch angles (it plays a file's first video track), so angle 1 is the title's row and other angles are reported in
info.log and not listed (Andy chose this over listing each angle).

### AS-T1 — TOY_STORY_5_DISC2 loads
- **Description:** the disc that found it.
- **Steps:** Close the app, rebuild, run (after the rip queue). Load Disc on TOY_STORY_5_DISC2 (run Info again if the row asks).
  Expect: the disc loads with its titles listed; info.log has "title 1: angle 2 (MakeMKV row 1) not listed, angle 1 is used";
  title 1 is 1:41:06 with 37 chapters, verified (chapter check as for any DVD title).
- **Result:** PASSED 2026-12-22 (Andy). info.log run 21:17:41 has the angle 2 line for MakeMKV row 1.

### AS-T2 — Other DVDs as before
- **Description:** a title with one angle has no angle field, so nothing changes for it.
- **Steps:** Run Info on another DVD already loaded before (any). Expect: the same titles and checks as its last info.log, no
  "angle" line.
- **Result:** PASSED 2026-12-23 (Andy). Weird_Al_Yankovic, info run 10:34:37: the same titles and checks as its 12-20 run (3
  listed, 2 passed), no "angle" line; its record differs only by the video sizes now kept.

## Group AT — Resolution labels on Rip's main titles, and extras from two discs (Andy 2026-12-22)

BLUESBROTHERS_UPK1 (4K) and BLUES_BROTHERS_DOM (1080p) were ripped one after the other into the same movie folder under the
same names. MEASURED in H:\Video\The Blues Brothers (1980) {tmdb-525}: the main title and the three featurettes are the 1080p
disc's sizes (24,431,571,373 bytes main title against UPK1's 46,797,589,906 in its rip.log); only UPK1's edition survived, its
name misspelt "Exteneded". Rip named files from the match alone and moved with overwrite, and the overwrite question only saw
files on disk at the click. Andy chose to have Rip label main titles and editions as Remux does, over leaving naming to Remux
(which assumes the output mirrors its input in about ten places). Extras: the copy kept goes 1080p, 2160p, 720p, 576p, 480p, a
tie keeping the first; they are not asked about. Main titles, editions and episodes are still asked about. The label comes from
the ripped file (mkvmerge -J); the question at Rip Disc uses MakeMKV's video size, read by the info run from now on. One
backlog item left open: a failed final move still deletes the finished rip (Rip output safety, item 4).

### AT-T1 — Blues Brothers UHD's main title is -2160p
- **Description:** the 4K disc of the pair.
- **Steps:** Close the app, rebuild, run (after the rip queue). Clear the movie folder's files for a clean start. Back up
  BLUESBROTHERS_UPK1 again (so its info run keeps the video sizes), name as before and Rip Disc. Expect: rip.log has "title
  29: video 3840x2160, 2160p" and the main title is "The Blues Brothers (1980) {tmdb-525}-2160p.mkv"; the edition likewise
  ends "-2160p"; the featurettes have no label.
- **Result:** PASSED 2026-12-29 by the files: the main title and the edition end "-2160p", the featurettes have no label (Andy)

### AT-T2 — Blues Brothers DOM beside it
- **Description:** the second disc of the same movie.
- **Steps:** Back up and name BLUES_BROTHERS_DOM again and Rip Disc. Expect: no overwrite box (nothing of its own name is
  there); its main title and edition end "-1080p" beside the 2160p ones; for each featurette rip.log says "kept the 1080p copy
  already at ..." or "this 1080p rip replaces the 2160p copy at ...", by the 4K disc's featurettes' size; the trailer, only on
  this disc, is moved in. The row completes. In Plex, the movie shows two versions.
- **Result:** PASSED 2026-12-29 by the files and rip.log: both "-1080p" files beside the 2160p ones, one copy of each featurette, the trailer moved in (Andy)

### AT-T3 — A main title already there is asked about
- **Description:** the question stays for everything but extras.
- **Steps:** Clear one ripped main title's row (Clearing a Title) on either disc and Rip Disc again. Expect: the overwrite box
  lists the labelled main title; Continue rips and replaces it (rip.log has no "kept" line for it).
- **Changed steps:** HAMILTON_NTSC (one title). Its ISO was put back in ISO\ and its record edited so title 1 is named but not
  ripped, in place of clearing it in the app (T-T1..T-T4 cover clearing).
- **Result:** PASSED 2026-12-23 (Andy: worked as expected). The box came up; rip.log 10:28:50: title 1 720x480, 480p, ripped, no
  "kept" line; the -480p file was replaced (written 10:28:58, 3,703,240,513 bytes) and the disc completed.

### AT-T4 — A TV disc as before
- **Description:** a TV disc's titles aren't labelled.
- **Steps:** Rip a TV disc (episodes and an extra). Expect: names as before, no label, no "video ... p" lines for episodes;
  existing episode files are asked about as before.
- **Result:** PASSED 2026-12-23, from the logs and files: Picard S1 D1, D2 and D3 ripped one after another from 10:16, 31 of 31
  titles, each at its logged size under its own name, no label on episodes or extras, no "video ... p" line for an episode; all
  three discs complete. The question for an episode already there was not reached (nothing was there).

## Group AU — A load still on its way when the player is closed (Andy 2026-12-22)

Load Disc waits for the disc before to stop before opening VLC. A Rip Disc clicked in that wait
closed nothing, and the load then opened the player anyway (BLUES_BROTHERS_DOM, 21:21). Every
close of the player now cancels a load still waiting (`ClosePlayer` moves the play ticket on).

### AU-T1 — Rip Disc straight after Load Disc
- **Description:** a Rip Disc clicked while the player is still loading stops the load.
- **Steps:** Load a disc and click Rip Disc at once, before the picture shows. Expect: the player
  panel shows no disc playing and stays empty, player.log ends with no new load after it, and the rip queues.
- **Result:** PASSED 2026-12-23 (Andy). STAR TREK PICARD S2 D3: opened 10:31:02.497, closed 10:31:04.226 at Rip Disc, no new load
  after it, rip started 10:31:04. The click came after VLC had opened, so the short wait before it (0.6 s here) was not hit.

### AU-T2 — Load and Cancel as before
- **Description:** Cancel during a load, and a second Load Disc, still work.
- **Steps:** Load a disc and click Cancel at once: nothing opens. Load it again and let it play: it plays.
  Load another disc while it plays: the first closes and the second plays.
- **Result:** PASSED 2026-12-23 (Andy). S2 D3 opened 10:30:10.567 and stopped 0.4 s later; loaded again 10:30:32 and played; S2 D1
  loaded over it at 10:30:45, D3 closing first.

## Group AV — Clip titles checked against a playlist they are the main clip of (Andy 2026-12-22)

STAR TREK PICARD S2 D3: every special feature showed "not listed by MakeMKV" when picked. MEASURED: each feature's
playlist is its clip then a 1.0 s clip 00016 (00202 = 00003 723.43 s + 00016; 00203 = 00007; 00204 = 00013; 00205 = 00014;
00206 = 00015), and MakeMKV listed the clips (00003.m2ts ...), not the playlists, with runtimes matching the clips. With no
playlist of the clip alone those rows stayed unverified with no playlist. A clip row's own playlist can now be one that clip
is the main clip of (once, longest item, at least 95%: MplsPlaylist.MainClip, shared with rule (a) of group AP).

### AV-T1 — Picard S2 D3's features checked
- **Description:** the five features' rows are verified.
- **Steps:** Rebuild, run Info again on STAR TREK PICARD S2 D3. Expect: in info.log, "title N 00003.m2ts: runtime 723 s, its
  clip in 00202.mpls 723.43 s" and the same for 00007/00203, 00013/00204, 00014/00205, 00015/00206; those rows verified; the
  1-53 s clip rows (00005, 00009, 00016, 00017, 00042, 00043) still unverified with their note.
- **Result:** PASSED 2026-12-23. Info run 09:28: all five "its clip in 0020x.mpls" lines, runtimes within 0.6 s; the short clip rows still unverified.

### AV-T2 — Picard S2 D3's feature picks name their titles
- **Description:** picking a feature in the player reports its row.
- **Steps:** Load the disc and pick each special feature. Expect: the Played box shows each as its title, never "not listed by
  MakeMKV"; the episodes and 00201 as before.
- **Result:** PASSED 2026-12-23 (Andy: "the extras are recognized"). player.log 09:28: 00202 -> title 33, 00203 -> title 35;
  09:49-09:51 all five: also 00204 -> 37, 00205 -> 38, 00206 -> 39.

### AV-T3 — Rule (a) as before
- **Description:** the picks' clip match uses the shared test and behaves as before.
- **Steps:** Load 101_DALMATIANS_DE and pick the first bonus feature. Expect: player.log has "playlist 00200 plays 00404's clip
  00301 ... counts as 00404" and the feature is the pick (as AP-T1); 00211-00216 not matched.
- **Result:** PASSED 2026-12-23, second try. player.log 10:52-10:53: 00200 counts as 00404 at the open, nothing for 00211-00216;
  picked, held (as 00404), skipped, and shown as "Playlist 00404 -> title 78 0:01:46". The first try, 10:35, never reached the
  menu: VLC locked up after the language pick, which is VLC's own bug (see Known Issues).

## Group AW — The Blu-ray log, and what MakeMKV leaves running (Andy 2026-12-23)

2026-12-22: the player could not start, because the Blu-ray log `bd_debug.log` was open in a java.exe MakeMKV had started and
left running after makemkvcon and the app had closed. How java.exe came to have it open is a theory, not measured: passed on
from the app when it started makemkvcon. Two changes: the log has its own name each time the app runs, `bd_debug_<number>.log`,
and old ones are deleted when nothing has them open (`VlcStart`); and whatever a MakeMKV run leaves running is ended with it
(`ProcessJob`). Also changed: how Rip Disc remembers which files were agreed to be replaced (two compile warnings).

Setup, done 2026-12-23: MARVEL_STUDIOS_THUNDERBOLTS_HD.iso moved from Completed\ to ISO\, and its record renamed
`disc.json.before-AW`, so its info runs by itself when the Backup folder loads. Both put back 2026-12-23, after AW-T1 and AW-T2 passed.

### AW-T1 — Closing the app during an info run
- **Description:** MakeMKV and its java.exe end when the app closes.
- **Steps:** Task Manager, Details: end any java.exe and makemkvcon64.exe. Rebuild, start the app, Rip mode, Backup folder
  F:\rips. MARVEL_STUDIOS_THUNDERBOLTS_HD starts its info run by itself. Once makemkvcon64.exe is in Task Manager, close the
  app. Expect: makemkvcon64.exe goes, and no java.exe is left.
- **Result:** PASSED 2026-12-23 (Andy: neither process left running). info.log: the run started 09:57:37 and stops part way
  through MakeMKV's listing at 09:57:48.

### AW-T2 — An info run leaves no java.exe
- **Description:** what MakeMKV leaves running is ended when the run finishes.
- **Steps:** Start the app again and let that disc's info run finish. Expect: java.exe shows in Task Manager during the run and
  is gone once the row moves on to the chapter check; the disc ends Ready; info.log's new run lists 329 titles, 328 passed, with
  no "its output was still held open" and no "won't be ended" line.
- **Result:** PASSED 2026-12-23 (Andy: no java.exe left in Task Manager). Info run 09:48:11: 329 titles listed, 328 passed, no
  "still held open" and no "won't be ended" line; the same disc's run on 12-20 had the held-open line.

### AW-T3 — A held Blu-ray log doesn't stop the player
- **Description:** the player starts while another program has an old log open; the old log is deleted once it is let go.
- **Steps:** Close the app. Run F:\rips\AW-T3_hold_log.bat, which opens bd_debug.log beside the Debug exe as java.exe had it,
  and leave its window open. Start the app and Load Disc on STAR TREK PICARD S2 D3. Expect: it plays, and a pick shows in the
  Played box as before; bd_debug.log and one bd_debug_<number>.log are beside the exe. Close the app, press Enter in the
  window, start the app and load the disc again. Expect: it plays, and only one bd_debug_<number>.log is there, with a new number.
- **Result:** PASSED 2026-12-23 (Andy: no issues). player.log: with the log held, loaded 10:05:14 and 00101 -> title 14; let go
  about 10:05:55; loaded again 10:06:27, 00202 -> title 33. Only bd_debug_49524.log left beside the exe.

### AW-T4 — Subtitle Edit stays open
- **Description:** a program the user works in is not ended with the app.
- **Steps:** Remux: select a file, Open in SubtitleEdit, then close the app. Expect: Subtitle Edit stays open.
- **Result:** PASSED 2026-12-30

### AW-T5 — A rip as before
- **Description:** the ripping connection still works with its clean-up, and the "already exists" question still replaces the
  files agreed to.
- **Steps:** Covered by running AT-T3. Also expect: the agreed file is replaced; when the rip ends no makemkvcon64.exe or
  java.exe is left; rip.log has no "won't be ended" line.
- **Result:** PASSED 2026-12-23. Picard S1 D1-D3 ripped 31 of 31, no "won't be ended" line, and no makemkvcon64.exe or java.exe
  afterwards (Andy); the agreed file was replaced in AT-T3.

## Group AX — The chapters MakeMKV leaves out of a DVD title (Andy 2026-12-23)

Weird_Al_Yankovic: title 3 plays 7:55, but its row said 4:38 and was amber. MEASURED: the title is The Tomorrow Show (chapter 1,
278.7 s), The Weird Al Show (chapter 2, 195.4 s) and 1.3 s; the first two each end in a cell command that always jumps to title
30, and the menu starts the second at chapter 2. MakeMKV: "Cells 2-3 were removed from title end". Its manual mode given "3:1;2"
lists both, 4:38 and 3:15 (Andy, MakeMKV's own window, 2.1.0). Design (Andy 2026-12-23): rows 3.1 and 3.2, under 2 s left out
passes, the parts left out ripped in manual mode, the pick told apart by the chapter it started on.

Checked before the tests by running the new code on the IFOs and info of the 17 DVD backups: Weird_Al_Yankovic title 3 becomes
3.1 0:04:38 and 3.2 0:03:15 (169,293,824 bytes, the 161.4 MB MakeMKV's window shows); SB30NNW1's 12, 43, 47 and 48 pass and its 6
becomes 6.1 and 6.2; every other title comes out as its saved record has it.

Setup, done 2026-12-23: Weird_Al_Yankovic's record (nothing named in it) renamed `disc.json.before-AX`, so its info runs by itself.

### AX-T1 — Weird Al's title 3 listed as 3.1 and 3.2
- **Description:** what MakeMKV leaves out gets a row of its own.
- **Steps:** Close the app, rebuild, start it with Backup folder F:\rips. Weird_Al_Yankovic runs its info by itself; Load Disc.
  Expect: rows 1 (1:25:18), 3.1 (0:04:38), 3.2 (0:03:15) and 29 (0:02:41), none amber; info.log has "title 3: MakeMKV left out
  chapter 2. Listed as 3.1 (chapter 1, 0:04:38), 3.2 (chapter 2, 0:03:15)".
- **Result:** PASSED 2026-12-23. Info run 16:48:08: title 3 listed as 3.1 (chapter 1, 0:04:38) and 3.2 (chapter 2, 0:03:15), 4 of 4 passed.

### AX-T2 — Each menu button picks its own part
- **Description:** the pick goes by the chapter the disc started the title on.
- **Steps:** In the bonus menu pick The Tomorrow Show, then The Weird Al Show, then My Bologna. Expect: "Title 3.1 00:04:38", with
  row 3.1 selected; "Title 3.2 00:03:15", with row 3.2 selected; title 29 as before. player.log has "started on chapter 1" and
  "started on chapter 2".
- **Result:** PASSED 2026-12-23. player.log 16:51: chapter 2 -> "Title 3.2 00:03:15", chapter 1 -> "Title 3.1 00:04:38", title 29 as
  before. My Bologna is a hidden button on the bonus screen: Up from The Weird Al Show.

### AX-T3 — Both parts rip
- **Description:** the part MakeMKV leaves out rips through its manual mode, the rest as before.
- **Steps:** Name all four rows and Rip Disc. Expect: 4 of 4 ripped, 3.2 last; rip.log has "MakeMKV asked which titles to open:
  3:2"; 3.1's file plays The Tomorrow Show and 3.2's The Weird Al Show, each whole; the ISO moves to Completed.
- **Result:** PASSED 2026-12-23. rip.log 16:56:03: 4 of 4, 3.2 last, "MakeMKV asked which titles to open: 3:2", 0.985 of its size on the
  disc; 3.1 runs 278.98 s and 3.2 195.63 s, both read through with no errors; the ISO moved to Completed.

### AX-T4 — Another DVD as before
- **Description:** a DVD with nothing left out is listed and picked as it was.
- **Steps:** Load WEIRD_AL_ALPOCALYPSE and play from its menu. Expect: rows 1 and 4 as before, neither amber, and the Played box names
  title 1.
- **Result:** PASSED 2026-12-23, on 1SCORPION_KING_2KULL_CONQUEROR instead, a DVD first loaded with the new build. Info run 17:34:58:
  6 titles listed, 6 passed, none in parts; player.log 18:13: the pick named title 12 (1:35:16), which ripped 1 of 1. Alpocalypse
  itself listed titles 1 and 4 and title 1 ripped, but it wasn't played from its menu with the new build.

## Group AY — DVD titles MakeMKV lists more than once (Andy 2026-12-23)

LOONEY_TUNES and LT_GC_Road_Runner (Golden Collection Volume 2, discs 1 and 2): the info stage failed at 17:52 with "MakeMKV lists
title 21 more than once." MEASURED in their IFOs: title 21 has four program chains and title 23 two, one cell each, and MakeMKV has
a row for every chain ("Title #21/1 was added"). Title 21's commands choose the chain by the player's region; frames of each show
copyright warnings (international, Japan, Asia, Latin America), and title 23 is the FBI warning, then the Warner logo. Design
(Andy 2026-12-23, option A): each row a part, as in group AX.

Checked before the tests by running the new code on the IFOs and info of 21 DVD backups: on both discs title 21 becomes 21.1-21.4
(0:21, 0:11, 1:06, 0:29) and title 23 becomes 23.1 and 23.2 (0:11, 0:12), every listed title passes, and the other discs come out as before.

Not tested: a menu pick of such a title. The disc plays these by itself at start-up, so no button on these discs starts one.

### AY-T1 — Looney Tunes discs' info completes
- **Description:** a title listed more than once no longer stops the info stage.
- **Steps:** Close the app, rebuild, start it. Both discs run their info by themselves; Load Disc on each. Expect: neither row red;
  LOONEY_TUNES lists 21.1-21.4, 23.1 and 23.2 among its titles, and so does LT_GC_Road_Runner; none amber.
- **Result:** PASSED 2026-12-23. Info runs 18:28:09: LOONEY_TUNES 29 listed, 29 passed; LT_GC_Road_Runner 27 of 27; both list 21.1-21.4,
  23.1 and 23.2. LTGC2_DISC3 (30 of 30) and LTGC2_DISC4 (33 of 33, as 22.1-22.4, 24.1 and 24.2) are built the same way and listed too.

### AY-T2 — A cartoon picks and rips as before
- **Description:** the rest of the disc works as any DVD.
- **Steps:** On LOONEY_TUNES, pick cartoons from the menu, name them, leave 21.1-23.2 unnamed, Rip Disc. Expect: each pick selects its own
  row; every named title rips; the unnamed parts don't.
- **Result:** PASSED 2026-12-27. LOONEY_TUNES 19 of 19 ripped, LT_GC_Road_Runner 18 of 18.

## Group AZ — Naming with the keyboard, the player's border, the DVD size range (Andy 2026-12-27)

Asked for while naming discs. Tab moves only between the player and the selected title's Type and Name; Alt+F is Find; the player's border
is 5 px and stays green while another app is in front. The DVD size range goes from 0.95-1.00 to 0.85-1.00: LOONEYTUNES_GOLD_VOLUME6_DISC4's
titles 4 and 12 were rejected at 0.945 and 0.946. MEASURED in the ISO: both hold a 10 MB audio track the title doesn't offer, and are 0.980
without it.

### AZ-T1 — The player's border
- **Description:** easier to see, and green for as long as the player is the selected control.
- **Steps:** Load a disc. Click another program, then come back. Then click the disc name box. Expect: a thicker green border, still
  green while the other program is in front; the arrow keys work on coming back; grey once the name box is clicked. The video doesn't change size.
- **Result:** PASSED 2026-12-27.

### AZ-T2 — The naming loop
- **Description:** Tab goes player, Type, player, with Shift+Tab from Type to Name.
- **Steps:** On a disc that has been through Find, play an extra from the menu and close the Played box. Tab, choose a type with the keys,
  Shift+Tab, type a name, Tab, Tab. Then click the disc name box and Tab. Expect: Type of the title played; its Name, open for typing;
  Type; the player, green and taking the arrow keys; the name is kept. From the disc name box, Tab goes to the player.
- **Result:** PASSED 2026-12-27.

### AZ-T3 — A pick with no single title
- **Description:** Tab can't lead to the title picked before.
- **Steps:** Play something the Played box can't tie to one title (two titles listed, or "not listed by MakeMKV"), then Tab. Expect: no row
  selected; Tab stays on the player. Click a row, then Tab: its Type.
- **Result:** PENDING, waits for a disc with such a pick

### AZ-T4 — Alt+F is Find
- **Description:** Find without the mouse.
- **Steps:** With a disc loaded, press Alt+F with the player selected, Cancel, then again from the disc name box. Press F alone in the player.
  Expect: Find's list opens both times; F alone does nothing.
- **Result:** PASSED 2026-12-27.

### AZ-T5 — A DVD title with an audio track it doesn't offer
- **Description:** a complete rip isn't rejected for its size.
- **Steps:** LOONEYTUNES_GOLD_VOLUME6_DISC4 is complete, ripped 2026-12-27 from titles 24 and 25 in place of 4 and 12, so it isn't redone.
  Runs on the next DVD with such a title. Expect: rip.log shows the title between 0.85 and 0.95 of the disc's size with no REJECTED line,
  its # goes green, and the file plays to the end.
- **Result:** PENDING, waits for a disc with such a title

## Group BA — Alt keys for Apply and Rip Disc, and holding Alt to see them (Andy 2026-12-27)

Alt+A is Apply and Alt+R is Rip Disc, beside Alt+F for Find. Holding Alt shows the letter on each button whose key would work now. Alt+F
moved into the shared `AltKeys`, so it is tested again here.

### BA-T1 — Holding Alt shows the letters
- **Description:** a box with the letter on each button that can be used, and on no other.
- **Steps:** Load a disc that has been through Find, change a name, click the player and hold Alt. Let go. Apply, then hold Alt again.
  Expect: F on Find and A on Apply, none on the greyed Rip Disc; the boxes go on letting go, the File menu isn't selected and the player
  still takes the arrow keys. After Apply: F and R, none on Apply.
- **Result:** PASSED 2026-12-27.

### BA-T2 — The three keys
- **Description:** each clicks its button, from the player and while typing a name.
- **Steps:** From the player press Alt+F, then Cancel. Type a name in a row and, still in the box, press Alt+A. Then press Alt+R and Cancel.
  Expect: Find's list; the name saved; the Rip Disc confirm, and nothing ripped.
- **Result:** PASSED 2026-12-27.

### BA-T3 — Alt+Tab and a quick tap
- **Description:** the boxes stay out of the way of what Alt already does.
- **Steps:** Alt+Tab quickly to another program and back. Hold Alt until the boxes show, then press Tab to switch. Come back and tap Alt.
  Expect: no boxes on the quick switch; the boxes go when the window is left; the tap selects the File menu as before.
- **Result:** PASSED 2026-12-27.

### BA-T4 — A complete disc
- **Description:** Alt+A can't reopen a finished disc.
- **Steps:** With a complete disc loaded (the button reads Edit), hold Alt, then press A. Expect: no boxes; nothing happens; Edit still
  works with the mouse.
- **Result:** PASSED 2026-12-30

## Group BB — The disc list from the keyboard (Andy 2026-12-27)

Enter on a disc's row loads or stops it, and Alt+D goes to the list from anywhere, since loading a disc gives the keys to the player.

### BB-T1 — Alt+D and Enter
- **Description:** from one disc to the next without the mouse.
- **Steps:** Load a disc. Hold Alt, then press D. Enter. Enter again. Alt+D, down arrow, Enter. Expect: a D on the disc list while Alt is
  held; the loaded disc's row takes the keys; it stops, its row still selected; it loads again and the player takes the keys; the next
  disc loads in its place.
- **Result:** FAILED 2026-12-27: Alt+D a second time lit up the File menu.
- **Remediation:** the letter was taken in WPF's Preview event, so WPF never saw it and took the release of Alt for a tap of Alt alone, which
  opens the menu bar. The keys are now read in KeyDown and KeyUp, and the release of an Alt that was used is kept from the menu bar.
- **Changed steps:** as above, then Alt+D several times in a row, letting go of D first and then of Alt first. Expect also: the File menu never
  lights up.
- **Rerun result:** PASSED 2026-12-27.

### BB-T2 — A disc being ripped
- **Description:** Enter never cancels, and the arrow keys pass over the row without closing the loaded disc.
- **Steps:** Start a rip and load another disc. Change a name without applying it. Alt+D, then move onto the ripping disc's row and back.
  Then move onto it and press Enter. Expect: the loaded disc keeps playing and its typed name is still there; Enter asks about the
  unapplied name (group BD), and after Discard lists the ripping disc's titles, locked; the rip goes on.
- **Result:** PASSED 2026-12-27.

### BB-T3 — Holding Enter
- **Description:** the Enter that loads a disc doesn't choose from its menu.
- **Steps:** On a disc's row, press Enter and hold it until the disc is playing. Let go, then press Enter in the player. Expect: nothing is
  chosen while it is held; the new press chooses as usual.
- **Result:** PASSED 2026-12-27.

## Group BC — Arrow keys in the app's boxes (Andy 2026-12-27)

Left and Right move between a box's buttons and the blue highlight goes with them; Enter presses the highlighted one. Every box starts where
it did before.

### BC-T1 — A question box
- **Description:** the highlight follows the arrow keys, and Enter presses it.
- **Steps:** Alt+R on a disc ready to rip. Right, Left, Left, Enter. Then Alt+R, Right, Enter, and cancel the rip. Expect: it opens with
  Cancel blue; Confirm turns blue and Cancel grey, then back; the last Left does nothing; Enter cancels. The second time the rip starts.
- **Result:** PASSED 2026-12-27.

### BC-T2 — Boxes with a list
- **Description:** they open on the list as before, and the arrow keys work on the buttons.
- **Steps:** Alt+F. Up and Down, then Tab to the buttons, Left and Right. Then pick "No match" and press Enter. Expect: the arrows move in
  the list with Pick blue; on the buttons the blue follows; the next box has only Movie blue, and Right moves to TV show.
- **Result:** PASSED 2026-12-27.

### BC-T3 — A box with a text box
- **Description:** typing isn't disturbed.
- **Steps:** In Remux, rename a file. Left and Right in the name, then Tab to the buttons and Left, Right. Expect: the arrows move the caret
  in the name with OK blue; on the buttons the blue follows.
- **Result:** PASSED 2026-12-27.

## Group BD — A warning before unapplied changes are lost (Andy 2026-12-27)

Stop, loading another disc and closing the app dropped names not yet applied with no word. They now ask, only when there is something to lose.

### BD-T1 — Stop and Load Disc
- **Description:** asks, with Cancel as the default, and Cancel keeps everything.
- **Steps:** Change a name without applying it and Stop the disc. Enter. Then Load Disc on another disc, Right, Enter. Then change nothing
  and Stop. Expect: a box naming the disc, Cancel blue; Enter leaves the disc playing and the name there; Discard loads the other disc; the
  last Stop doesn't ask.
- **Result:** PASSED 2026-12-27.

### BD-T2 — A name still being typed, and closing the app
- **Description:** text in the box counts, and closing asks once.
- **Steps:** Type in a Name cell and, without leaving it, close the app. Cancel. Close it again and Discard. Expect: the box; the app stays
  open with the name there; the second time the app closes, with no second box.
- **Result:** PASSED 2026-12-27.

## Group BE — Tab goes player, Name, Type (Andy 2026-12-27)

Changed after using the first loop (AZ-T2, player, Type, player): the new order follows the screen, and the Name the app opens itself on a TV
disc. Shift+Tab is the reverse. Enter in a Name now stays on its row; the grid's own Enter moved to the row below.

### BE-T1 — The loop on a movie disc
- **Description:** Tab one way, Shift+Tab the other, main titles passed over.
- **Steps:** Play an extra and close the Played box. Tab, type a name, Tab, choose a type, Tab. Then play the main movie; Shift+Tab, choose
  Main title, Tab; then Tab again. Expect: Name, Type, then the player, with both kept; Shift+Tab goes straight to Type and Tab back to the
  player; the last Tab passes over Name to Type.
- **Result:** PASSED 2026-12-27.

### BE-T2 — An episode picked with Enter
- **Description:** the automatic step on a TV disc is unchanged, and Enter stays on the title.
- **Steps:** On a TV disc play an unnamed episode and close the Played box. Pick the episode with Enter, then Tab. Do another by clicking the
  episode in the list, then Tab, Tab. Expect: Name opens with the episode list and Type set to Episode; Enter picks it and goes to the same
  row's Type; Tab goes to the player. After the click: Type, then the player.
- **Result:** PASSED 2026-12-27.

### BE-T3 — An episode that is a special
- **Description:** Shift+Tab from Type reopens the Name with the right list.
- **Steps:** On a TV disc, with Name open after a pick, Tab, choose Special, Shift+Tab. Expect: Name opens with the show's specials.
- **Result:** PASSED 2026-12-27.

## Group BF — Files joined into one title (Andy 2026-12-28)

Remux writes several files as one. The two test clips are in `H:\Video\Join Test (2026)`, made by Claude and removed when the group passes.

### BF-T1 — Chuck Jones, joined and run
- **Description:** picking files, one title with its parts under it, one set of tracks, one row in the run, the parts moved together. Run after
  BF-T7, with its cuts on.
- **Steps:** Remux, Input `H:\Video`, Looney Tunes, Season 00. Click "... A Life in Animation - pt1", Ctrl+click pt2, right-click either, Join. Click
  each part and Play it. Click the title, tick the audio, Save Settings. Run only this title (Show individual files). Play the finished file across
  37:32, where the parts meet. Expect: no box at Join; one title without "pt1", both parts under it; Play plays the part clicked and the tables don't
  change; the title turns green; one row in the Run window, green at the end; one file of about 1:24:59 in Output that plays through the join with the
  sound in step; both parts in `Completed\`.
- **Result:** PASSED 2026-12-28.

### BF-T2 — Deleting settings, and Separate
- **Description:** the join and its settings are separate things.
- **Steps:** Same folder: join "The Boys from Termite Terrace" pt1 and pt2, and Save Settings. Right-click the title, Delete Settings File. Click another
  folder and come back. Save Settings again, then right-click, Separate. Expect: no box at Join; after Delete Settings File it is no longer green but
  still joined, and still joined on coming back; Separate asks first, then pt1 and pt2 are ordinary files again.
- **Result:** PASSED 2026-12-28.

### BF-T3 — Shift, Rename, and a name in use
- **Description:** picking a range, and the title's own name.
- **Steps:** Looney Tunes, Not in a season, Featurette: click the first Bugs Bunny 50th file, Shift+click the second, right-click, Join. Right-click the
  title, Rename, and correct "nniversary". Click another folder and come back. Separate. Expect: both files picked by the Shift+click; the title takes the
  corrected name and keeps it; after Separate the two files have their old names.
- **Result:** PASSED 2026-12-28.

### BF-T4 — Files that can't be joined
- **Description:** the compare table with a red row.
- **Steps:** Join Test (2026), Featurette: pick "Different Rate - Pt1" and "Different Setup - Pt1", Join. Expect: the table, with Video format
  mpeg2video and h264 in red reading "Can't join"; Close is the only button; the files stay as they were. (First written with the two Different Rate
  files; that refusal goes once Transcode keeps both rates, so a difference that can never be joined is used instead.)
- **Result:** PASSED 2026-12-28.

### BF-T5 — Different setup, joined anyway
- **Description:** the amber row, the missing setup data added, and a join mkvmerge warns about.
- **Steps:** Same folder: pick the two "Different Setup" files, Join, Cancel; Join again, Join Anyway. Without saving settings, run it. Play the result.
  Expect: the table with Video setup in amber, High and Main, and Cancel the blue button; Cancel leaves the files alone; the run copies both parts first,
  then the row is yellow and its hover says joined with a warning; the file plays through both parts; both parts are still in Input.
- **Result:** PASSED 2026-12-28.

### BF-T6 — The play window closes at the end
- **Description:** Play's window closes by itself when the file ends (Andy, using BF-T1).
- **Steps:** Play a file, click near the end of the seek bar, and let it finish. Play it again and pause it. Expect: the window closes when the file
  ends; Play opens it again from the start; paused, it stays open.
- **Result:** PASSED 2026-12-28.

### BF-T7 — Cutting the credits, and Preview Join
- **Description:** the two cut buttons, the preview, and Clear Cuts (Andy: part 1 has credits that shouldn't be in the middle).
- **Steps:** Chuck Jones, joined. Play pt1, go to about 37:28, then step with Cut point (Ctrl+Right) to the fade to black, Cut everything after. Play pt2, step
  to just after its title card, about 0:14, Cut everything before. Right-click the title, Preview Join. Then right-click pt1, Clear Cuts, and set its End again. Click another folder and come back.
  Expect: the buttons only show for a joined title's parts; each step pauses and shows a new picture, about half a second away; each says where it cut, and the part's line shows what is kept; the preview is about
  20 seconds, goes from the cartoon to "Process" with no credits or title card, sound in step, and closes at the end; Clear Cuts takes pt1's times off;
  the cuts are still there on coming back.
- **Result:** FAILED 2026-12-28: Cut everything before, pressed with the picture on black, kept the end of the title card.
- **Remediation:** the cut went to the nearest cut point, worked out from VLC's time, which can be a quarter of a second behind its picture. It
  now goes to the next cut point for a start and the last one for an end, and the picture moves there. The buttons, first named Start here and End
  here, were renamed for what they remove, and the Cut point buttons were added.
- **Rerun result:** PASSED 2026-12-28.

## Group BG — Words written exactly as shown (Andy 2026-12-28)

The Acronym List, renamed, with # for any number. Files: the Looney Tunes extras in H:\Video.

### BG-T1 — Numbers with letters on them
- **Description:** title case writes 50th, pt1 and pt. 2, and an entry taken off the list stays off.
- **Steps:** Preferences, File Management. Expect: "Write these exactly as shown", ending in WarGames, #th, #st, #nd, #rd, #s, pt#, pt #, pt. #. Take off
  "pt. #", OK. Remux, Input H:\Video, click Looney Tunes. Expect: "50th Anniversary pt1" and "pt2", and Bugs Bunny Superstar still "Pt. 2". Close the app and
  start it again. Expect: "pt. #" is still off the list. Put it back, OK, and click Looney Tunes again. Expect: Bugs Bunny Superstar "pt. 2".
- **Result:** PASSED 2026-12-28.

## Group BH — Joining different frame rates (Andy 2026-12-28)

Test files: H:\Video\Join Test (2026) (23.976 and 29.97, 20 seconds each), removed when the group passes.

### BH-T1 — Different frame rates, joined
- **Description:** frame rate is amber, and the joined file is tagged.
- **Steps:** Remux, Join Test (2026), Featurette: pick the two "Different Rate" files, Join. Expect: the table, with Frame rate 23.976 and 29.97
  in amber (Video setup is amber too), and Join Anyway. Join Anyway, then run it with no saved settings. Expect: the log says the parts have different frame
  rates and the file is tagged; the file plays through both parts.
- **Result:** PASSED 2026-12-28. Its picture was watched as the BH-T2 transcode.

### BH-T2 — Different frame rates, transcoded
- **Description:** a tagged file keeps both rates on the NVIDIA card, and any other file's command is as before.
- **Steps:** Transcode, Input F:\Remux: run Different Rate-featurette and Different Setup-featurette. Expect: both finish; only Different Rate's command has
  `-enc_time_base:v 1/120000`; it wrote 1,080 frames; both play through.
- **Result:** PASSED 2026-12-28. 1,080 of 1,080 frames, each at its own time; 960 of 960 in the ordinary file.

## Group BI — One file split into several (Andy 2026-12-28)

T1 to T3 use the Weird Al collection in H:\Video (24 music videos and a 0.8 s scrap). Clicked through first on a copy of the app running under Wine, on made clips.

### BI-T1 — Split by chapters, and naming
- **Description:** the chapter box, and names typed on the rows.
- **Steps:** Remux, Input H:\Video, the Weird Al collection. Right-click the main file, Split. Expect: 25 chapters with times. Tick All: "Makes 25 files". Split. Type a
  name on the first row, Enter, and one on the second. Expect: Enter goes to the next box. Click another folder and come back. Expect: the names are still there.
- **Result:** PASSED 2026-12-29. The chapter split was done on the Weird Al collection 2026-12-28; Enter and the names kept were checked in BI-T4's run.

### BI-T2 — Leave Out, Combine, and the play window
- **Description:** dropping a row, removing a split, and splitting while playing.
- **Steps:** Right-click the last row, Leave Out. Expect: "left out". Click row 3, Play. Expect: it opens at the third video. Go on a little, Split here. Expect: a new row
  under row 3. Close the window, right-click the new row, Combine with Above. Expect: the row is gone and row 3 ends where it did.
- **Result:** FAILED 2026-12-28: the scrap was left out, but a second Split here had split video 8 at 1:12 without being noticed.
- **Remediation:** Split here now says which file it split, and the new row is selected and scrolled to.
- **Rerun result:** PASSED 2026-12-29, on The Tomorrow Show in BI-T4's run: a split past the played row's end named the row it fell in.

### BI-T3 — Running a split
- **Description:** the new files written, named and titled in one run.
- **Steps:** File, Run Remux, Show individual files, tick only the main file, Start. Expect: 24 files in Output under their names, playing from their first picture to
  their last; the ripped file in Completed.
- **Result:** PASSED 2026-12-29, run again after the stray split from T2 was combined back: 24 files, video 8 whole again, the ripped file in Completed. The
  first run, 2026-12-28, made 25, the extra one from that split; its files and the scrap left out held every frame of the source (153,979).

### BI-T4 — Splitting by hand, and Undo Split
- **Description:** a file with no chapters, and undoing.
- **Steps:** Right-click a file with no chapters, Split. Expect: one row, no box. Play, Split here. Expect: two rows. Right-click the file, Undo Split. Expect: an
  ordinary file again.
- **Result:** PASSED 2026-12-29, on The Tomorrow Show (4:38, no chapters).

### BI-T5 — Changing one split file's type
- **Description:** Change Type on a row, and a valid type typed in its name, change that file only (Andy, 2026-12-29).
- **Steps:** Split The Tomorrow Show, Play, Split here twice, close the player. Expect: three rows, each "-featurette". Right-click row 1, Change Type, Short.
  Expect: Featurette is checked in the list; only row 1 becomes "-short". Type "Ant-Man" on row 2, Enter. Expect: "Ant-Man", still "-featurette". Type "Fat-trailer"
  on row 3, Enter. Expect: "Fat", "-trailer".
- **Result:** PASSED 2026-12-29. Typing a type in a name was then taken out (BI-T7).

### BI-T6 — Changing the main file's type
- **Description:** every row takes it, after a box that has Cancel as its default (Andy, 2026-12-29). Follows BI-T5.
- **Steps:** Right-click The Tomorrow Show, Change Type, Interview, Enter. Expect: the box says From multiple types, To -interview; Enter cancels and nothing changes.
  Again, with Change. Expect: the file moves under Interview and all three rows are "-interview". Rename it to end in "-featurette". Expect: the same box, From -interview.
  Change. Expect: everything is back under Featurette. Undo Split.
- **Result:** PASSED 2026-12-29. Changing the type in Rename was then taken out (BI-T7).

### BI-T7 — Types change by right-click only, and the selection after Split
- **Description:** a type typed in a name is refused, on a row and in Rename, and Split selects the first new file (Andy, 2026-12-29, after BI-T5: typing types would
  cause more problems than it's worth).
- **Steps:** Right-click The Tomorrow Show, Split. Expect: the new row is selected, not the file above it. Type "Fat-trailer" on it, Enter. Expect: a box says a name can't
  end in a type and to use Change Type; OK goes back to the name. Esc. Right-click The Tomorrow Show, Rename, change "-featurette" to "-short". Expect: a box says to use Change
  Type, and the file keeps its name. Undo Split.
- **Result:** PASSED 2026-12-29. The two boxes were then taken out (BI-T8).

### BI-T8 — A type typed in a name is just part of it
- **Description:** names aren't checked for types; what is typed is up to the user (Andy, 2026-12-29).
- **Steps:** Split The Tomorrow Show, type "Fat-trailer" on the row, Enter. Expect: no box; the name is "Fat-trailer" and the type still "-featurette". Undo Split.
- **Result:** PASSED 2026-12-29.

## Group BJ — Jobs cut off by a crash (Andy 2026-12-29)

The job tracker (jobs.json) and the box at start-up. Ending the app in Task Manager stands in for a crash. Run first on a copy of the app under Wine, with
stand-ins for the tools: remuxes and rips cut off and continued, tools ended with the app, a normal Cancel. Rips are tested with the next change, which moves
their titles into place together.

### BJ-T1 — A run cut off, and Continue
- **Description:** the partial file is deleted, finished files are kept, and only the rest runs.
- **Steps:** Run a Transcode (or Remux) of a folder with several files. After the second file finishes, end Transcode Tools in Task Manager. Expect: no ffmpeg or
  mkvmerge left running. Start the app. Expect: Interrupted Jobs, with the folder and how many files are done, Cancel blue; nothing left in Processing. Continue.
  Expect: the Run window opens and starts by itself with the files not done, asking nothing; at the end every file is in Output and the whole folder in Completed.
- **Result:** FAILED 2026-12-29: the box came up, disappeared and left the app looking frozen; on the next start it came back by itself.
- **Remediation:** the box opened while the app's windows were still coming up. It now waits until they are. Not seen on the copy under Wine, before or after. A continued
  run's folder or files are now checked in the Run window too (Andy).
- **Rerun result:** PASSED 2026-12-29: the 24 Weird Al videos transcoded over three starts, cut off twice.

### BJ-T2 — A backup cut off
- **Description:** the unfinished ISO is deleted instead of being read as a finished backup, and starting over needs the disc.
- **Steps:** Back up a DVD and end the app part way. Take the disc out and start the app. Expect: the backup listed, greyed, asking for the disc; its ISO gone. Close the app
  in Task Manager without answering, put the disc in, wait for it to be read, and start again. Expect: the backup checked. Continue. Expect: the backup runs from the start.
- **Result:** PASSED 2026-12-29, on 1SCORPION_KING_2KULL_CONQUEROR.

### BJ-T3 — Cancel in the box
- **Description:** Cancel takes the jobs off the list.
- **Steps:** Cut a run off again and start the app. Cancel. Start the app once more. Expect: finished files still in Output, sources still in Input; no box the second time.
- **Result:** PASSED 2026-12-29, on a Transcode of the Weird Al videos: the two finished ones whole in Output, all 24 sources in Input, nothing left in Processing.

## Group BK — A disc's titles move into place together (Andy 2026-12-29)

Finished titles wait in Ripping\ until the rip has been through every title. Run first on a copy of the app under Wine with a stand-in for MakeMKV: a rip
cancelled and ripped again after a restart, two rips cut off and continued, one title failing (the others moved), a folder that couldn't be made (the rips
stayed in Ripping\ and Rip Disc again only moved them).

### BK-T1 — A rip cancelled, then Rip Disc again
- **Description:** the finished titles wait, and aren't ripped twice.
- **Steps:** Rip Disc on a DVD with at least five named titles. When the row reads (3/N), look in Output. Expect: nothing from this disc but the Ripping folder.
  Cancel on the row. Expect: "Cancelled: 2 of N ripped, waiting in Ripping". Load the disc. Expect: the two titles' # cells green. Rip Disc. Expect: the box
  says "(2 ripped already)". Confirm. Expect: the row starts at (3/N). Leave it to rip.
- **Result:** PASSED 2026-12-29, on RIP_TEST (a copy of LT_GC_Road_Runner with seven titles named): 2 of 7 ripped at the cancel, then the rip started at the third title.

### BK-T2 — A rip cut off, and Continue
- **Description:** after a crash only the unfinished titles are ripped.
- **Steps:** While BK-T1's disc rips, once the row reads (4/N) or later, end Transcode Tools in Task Manager. Start the app. Expect: Interrupted Jobs with the rip
  and how many titles are done. Continue. Expect: the rip goes on at the title that was cut off.
- **Result:** PASSED 2026-12-29, on RIP_TEST: cut off in the fourth title, three kept, the fourth ripped again from the start.

### BK-T3 — A finished disc moves into place together
- **Description:** all titles arrive at once, under their names.
- **Steps:** Let BK-T2's rip finish. Expect: every title in its folder under its Plex name, no Ripping folder left, the ISO in Completed and the disc gone from the
  list.
- **Result:** PASSED 2026-12-29, on RIP_TEST: all seven in place at the recorded sizes, no Ripping folder, the ISO in Completed.

## Group BL — Auto-move leftovers and bit depth (Andy 2026-12-29)

### BL-T1 — Cancel while a finished folder is moving
- **Description:** the run waits for the move, and the folder that was running stays in Input. The last case of the auto-move testing (Open_Items 4).
- **Steps:** Run F:\rips\Move_Test.bat (copies two films, about 100 GB, and links Completed to H: so the move is a real copy). Remux, Input
  F:\rips\move_test\Input, Output F:\rips\move_test\Output. Run Remux, Select All, Start. When Move Test One turns amber, Cancel. Expect: "Job cancelled. Waiting
  for folder moves to complete…", the button reads "Please wait…" and can't be clicked; then "Moved: Move Test One (2001) (1 file)" and Close. Move Test Two
  has no color and is still in Input; no Processing folder in Output. Run Move_Test.bat again to remove everything.
- **Result:** PASSED 2026-12-29. Move Test One whole in Completed (on H:) and in Output, Move Test Two still in Input, no Processing folder.

### BL-T2 — Bit depth is shown
- **Description:** the source's bit depth in Remux, Transcode and the run's output (Andy, 2026-12-29).
- **Steps:** Input H:\Video. Remux, Howard the Duck, News: expect 10-bit under Bit Depth. Kull the Conqueror: expect 8-bit. Transcode, the same two: Track Info
  ends "10-bit" and "8-bit". The Video line of the next transcode's output has it after the fps.
- **Result:** PASSED 2026-12-29

### BL-T3 — H.264 from a 10-bit source comes out 8-bit
- **Description:** the Bit Depth dropdown (Andy, 2026-12-29); settings saved without one get the format's default. Every mix of source, format, depth and burn was
  first checked by its command, for both vendors.
- **Steps:** Transcode, Input H:\Video, Output F:\rips\remux_out_test. Select News under Howard the Duck, saved as h.264 before the dropdown. Expect: Bit Depth 8-bit.
  Run it, Continue to "already exists". Claude checks the output: 8-bit, every frame.
- **Result:** PASSED 2026-12-29: 8-bit H.264 (High), all 2,625 frames.

### BL-T4 — HEVC in 8-bit, and the locks
- **Description:** the choice works for HEVC too, and is fixed where it must be.
- **Steps:** Teaser under Howard the Duck (10-bit too): hevc (default) shows 10-bit. Choose 8-bit, save, select another file and come back. Expect: still 8-bit. Run it. Expect: the Video line reads "hevc → hevc_nvenc, ... 10-bit → 8-bit, preset p5". Claude checks
  the output. Select Twister's main title (HDR). Expect: 10-bit, greyed out, also with h.264 chosen; don't save. Thunderbolts' 2160p (Dolby Vision): greyed out.
- **Result:** PASSED 2026-12-29

### BL-T5 — A burn into 10-bit H.264
- **Description:** the picture is 8-bit while the subtitle is drawn; the output is 10-bit all the same.
- **Steps:** Transcode, Input H:\Video, Output F:\rips\remux_out_test. Teaser under Howard the Duck: h.264, 10-bit, Burn on one subtitle, save, run. Expect: it
  finishes, with the subtitle in the picture. Claude checks the output: 10-bit, 3,622 frames, no green bar at the bottom.
- **Result:** FAILED 2026-12-29: ffmpeg stopped at the first frame, "Frame size or format changed without filter graph reinitialization". Nothing was written, the
  source stayed in Input and the earlier output was kept.
- **Remediation:** the picture was converted to 10-bit after the subtitle was drawn, and that step can't take the change of size overlay_cuda makes. The encoder now
  writes 10-bit from the 8-bit picture (`-highbitdepth 1`), as for HEVC.
- **Rerun result:** PASSED 2026-12-29 by the file: 10-bit (High 10), 3,622 frames, the subtitle in the picture, no green bar.

### BL-T6 — The run lists only the tracks it uses
- **Description:** it listed every track as copied, burned-in and unchecked ones too (Andy, 2026-12-29: list what is done, not what is skipped).
- **Steps:** On the next transcode with a burned subtitle or an unchecked audio track, no test run of its own. Expect: the burned subtitle reads "burned in", and
  unchecked audio isn't listed.
- **Result:** PENDING

### BL-T7 — The preset list goes by the GPU vendor
- **Description:** with Intel chosen a file still offered NVIDIA's presets (Andy, 2026-12-29), and Intel's "faster" and "slower" were missing (Open_Items 1).
- **Steps:** Transcode, select a file with no saved settings. Preferences, Encode, GPU Vendor Intel, OK. Expect: Preset medium, and its list veryfast to veryslow, seven, no
  p1 to p7. Select News (saved for NVIDIA). Expect: red, and under the video table "Saved for NVIDIA, GPU Vendor is now set to Intel". Preferences, back to NVIDIA, OK. Expect: the
  warning gone. Select the first file again. Expect: p5, and None and p1 to p7 only.
- **Result:** PASSED 2026-12-29

## Group BM — Automatic backup and eject (Andy 2026-12-30)

Open_Items 5 and 6. A disc put in starts by itself; one already in the drive on opening the app or switching to Rip waits for the button. Run first on a
copy of the app under Wine with stand-in drives and a stand-in for MakeMKV: the waiting, the one box at a time, Cancel and the mode switch. Ejecting and
mounted ISOs can only be tested on Reliant. Backup Directory for the group: `F:\rips\auto_test`.

### BM-T1 — The two settings, and extras in two columns
- **Description:** both settings are off by default and at the top of the Rip tab (Andy, 2026-12-30).
- **Steps:** Preferences, Rip. Expect: "Start backups automatically when a disc is inserted" and "Eject the disc when its backup completes" at the top, both
  unticked; the extras types in two columns under them. Tick both, OK, open Preferences again. Expect: both still ticked.
- **Result:** PASSED 2026-12-30

### BM-T2 — A disc already in waits, one put in starts
- **Description:** only a disc already in the drive when the app opens waits for the button (Andy, 2026-12-30). The first build waited for a first Backup click
  even for a disc put in afterwards; changed the same day, when Andy ejected a disc, put it back and nothing started.
- **Steps:** Both settings on. Close the app, put disc 1 in, start the app in Rip mode and choose F:\rips\auto_test as the Backup Directory. Expect: nothing starts.
  Take the disc out and put it back. Expect: its backup starts by itself, and it ejects when it finishes. Put disc 2 in. Expect: the same.
- **Result:** PASSED 2026-12-30

### BM-T3 — Cancel leaves the disc alone
- **Description:** each disc gets one automatic try, and a cancelled backup doesn't eject.
- **Steps:** After BM-T2, put disc 3 in. When its backup starts, Cancel. Expect: the disc stays in and nothing starts again. Take it out and put it back. Expect: its
  backup starts. Cancel.
- **Result:** PASSED 2026-12-30

### BM-T4 — Two discs that each need a box
- **Description:** the second drive's box waits for the first one's answer (Andy, 2026-12-30).
- **Steps:** After BM-T3, put disc 1 in one drive and disc 2 in the other. Expect: one "already exists" box. Cancel. Expect: then the other disc's box. Cancel.
  Expect: both discs stay in and nothing starts.
- **Result:** PASSED 2026-12-30

### BM-T5 — Leaving Rip mode
- **Description:** a mode switch never starts a backup for a disc already in; one put in after it starts (Andy, 2026-12-30).
- **Steps:** After BM-T4, with both discs still in, switch to Remux and back to Rip. Expect: no box, nothing starts. Take a disc out and put it back. Expect: its
  "already exists" box. Cancel.
- **Result:** PASSED 2026-12-30

### BM-T6 — Eject by right-click
- **Description:** Eject on a drive's right-click menu (Andy, 2026-12-30).
- **Steps:** Right-click a drive with a disc in it, Eject. Expect: the tray opens. Put disc 3 in, click Backup, right-click the drive. Expect: Eject is greyed out. Cancel the
  backup, right-click, Eject. Expect: the tray opens.
- **Result:** PASSED 2026-12-30

### BM-T7 — A mounted ISO is left alone
- **Description:** Windows shows a mounted ISO as an optical drive; it isn't a disc put in.
- **Steps:** In Rip mode with the Backup Directory chosen, double-click an ISO in Explorer. Expect: it shows as a drive and no backup or box starts for it. Eject the
  mounted ISO in Explorer.
- **Result:** PASSED 2026-12-30

### BM-T8 — A disc put in before a Backup Directory is chosen
- **Description:** only a disc already in when the app opens or Rip is switched to is left alone (Andy, 2026-12-30).
- **Steps:** Open the app with the drives empty and put a disc in. Expect: a box asks for a Backup Directory. OK, choose F:\rips\auto_test. Expect: the backup starts by itself,
  or its "already exists" box comes up.
- **Result:** FAILED 2026-12-30: nothing started. A disc put in with no Backup Directory chosen was ignored.
- **Remediation:** the box asks for one, and the disc waits and starts once it is chosen.
- **Rerun result:** PASSED 2026-12-30

### BM-T9 — No Eject for a mounted ISO
- **Description:** ejecting one from the app left an empty drive behind until it was ejected in Explorer (Andy, 2026-12-30, during BM-T7), so the app doesn't offer it.
- **Steps:** Double-click an ISO in Explorer. In Rip, right-click its drive. Expect: Eject is greyed out. Right-click a real drive. Expect: Eject can be clicked. Eject the ISO in
  Explorer. Expect: its drive leaves the app's list.
- **Result:** PASSED 2026-12-30

## Group BO — View Command: saved and on screen (Andy 2026-12-30)

Open_Items 12. Replaces H-T6's "differ" warning. Run first on a copy of the app under Wine with stand-ins for ffprobe and mkvmerge: each case below came
out as written. Joined and split titles weren't run there.

### BO-T1 — View Command: Transcode
- **Description:** the saved command uses the file's own quality flags; only what was changed on screen is highlighted.
- **Steps:** Transcode, choose Input and Output. Select a file with two audio tracks and nothing saved, View Command. Expect: "Current settings - Not Saved", Not
  Saved in red. Close it, Save Transcode Settings, View Command. Expect: "Saved settings" and one command. In Preferences, Encode, change the quality flags'
  `-cq` number, OK. Select another file, then this one again. Expect: the amber line under the video table. View Command. Expect: one command, with the old number.
  Untick an audio track, View Command. Expect: Saved settings above Current settings - Not Saved, both with the old number, and only the audio track's
  parts highlighted. Put the number in Preferences back.
- **Result:** PASSED 2026-12-30

### BO-T2 — View Command: Remux
- **Description:** the button works for every file. A file with nothing saved and nothing changed is copied, so there is no command to show.
- **Steps:** Remux, choose Input and Output. Select a file with nothing saved, View Command. Expect: "No saved settings. A run copies this file as it is." Tick
  its tracks, View Command. Expect: Current settings - Not Saved. Save Remux Settings, View Command. Expect: Saved settings. Tick or untick a
  subtitle, View Command. Expect: both commands, with the subtitle's parts highlighted. Copy to Clipboard on each and paste. Expect: each gives its own command.
- **Result:** PASSED 2026-12-30

### BO-T3 — View Command: settings that can't be used
- **Description:** a run refuses a red file's saved settings, so the reason is shown with the on-screen command.
- **Steps:** Transcode, with a file that has saved settings. Preferences, Encode: set GPU Vendor to Intel, OK. Expect: the file is red. Select it, View Command. Expect:
  "The saved settings can't be used", that they were saved for NVIDIA, then Current settings - Not Saved. Set GPU Vendor back to NVIDIA. Expect: green again.
  Open the File menu. Expect: no Manage Files.
- **Result:** PASSED 2026-12-30

## Group BP — Always Convert to HEVC locks the format (Andy 2026-12-30)

The setting was meant to force HEVC and lock Output Format. It did neither: it only decided whether files with nothing saved were copied. Transcode never copies a
whole file now. Run first on a copy of the app under Wine with a stand-in for ffmpeg: the lock, the tooltip, both states and the run's commands came out as
written. No real encode was made there, and Dolby Vision was a made-up probe.

### BP-T1 — Always Convert to HEVC on: the format is locked
- **Description:** every file is HEVC, whatever was saved for it.
- **Steps:** Preferences, Encode: Always Convert to HEVC ticked. Transcode, select a file. Expect: Output Format on hevc (default), greyed out, with a question mark
  beside it. Hover over either. Expect: a tip saying the setting is on and where to turn it off. Select a Dolby Vision file. Expect: copy (DoVi), greyed out, and a
  tip about Dolby Vision.
- **Result:** PASSED 2026-12-30

### BP-T2 — Always Convert to HEVC off: the row decides
- **Description:** the format saved with the file is used, a file with nothing saved is still transcoded, and turning the setting on overrides H.264 without losing it.
- **Steps:** Select a file, then untick Always Convert to HEVC in Preferences, OK. Expect: Output Format offers only hevc (default) and h.264, and the question mark is gone. Choose h.264, Save.
  File, Run Transcode: tick that file and one with nothing saved, with Test Mode off, Start. Expect: an ffmpeg command for each, h264_nvenc for the first and
  hevc_nvenc for the second, and no robocopy. Cancel once the second starts. Tick the setting again and select the first file. Expect: hevc (default), locked, and
  hevc_nvenc in View Command. Untick it. Expect: h.264 is back. Put the setting back as you want it.
- **Result:** PASSED 2026-12-30

## Group BQ — The app copies files itself (Andy 2026-12-30)

Open_Items 13. Run first on a copy of the app under Wine: a 1.5 GB copy matched byte for byte and kept its date, Cancel left nothing behind, and a full disk failed
the file without touching the one already in Output. Folders: Input `F:\rips\copy_test\Input` (a copy of Space Buddies), Output `F:\rips\copy_test\Output`.

### BQ-T1 — A Remux file with nothing saved is copied
- **Description:** the copy shows progress and lands in Output with the source's date and size.
- **Steps:** Preferences, Remux. Expect: only MKVMerge Options. Remux with the group's folders, save nothing. File, Run Remux, tick Space Buddies, Start. Expect: a
  "Copying:" line, Progress climbing to 100%, then "Copied" and the size, for each file; no robocopy. The folder turns green and moves to Completed. Play the
  copied movie. Expect: it plays. Claude checks the copies against the originals.
- **Result:** PASSED 2026-12-30. All four copies matched byte for byte and kept their dates.

### BQ-T2 — Cancel stops a copy
- **Description:** Cancel works during a copy and leaves no partial file.
- **Steps:** The group's folders, with Cancel Test (2001) in Input: an 80 GB dummy file, since Reliant copies 4 GB in two seconds. File, Run Remux, tick Cancel Test, Start,
  and Cancel while Progress is climbing. Expect: "Job cancelled." within a second or so, and no Cancel Test or Processing folder in Output. Refresh, tick it, Start.
  Expect: it copies to 100%.
- **Result:** PASSED on rerun 2026-12-30. The first run stopped Visual Studio's debugger at the cancel's exception (handled, not a crash); the copy now stops without
  one. The last step, copying it in full afterwards, wasn't run; BQ-T1 covers a full copy.

## Before this document

Earlier rounds were recorded only in the session handoffs (`vlc_menu_probe\docs\handoffs`):
2b-A (passed 2026-11-21), 2b-B's 14 tests (handoff 2026-11-23) and the 2b-B/2b-C re-test R1–R19
(all passed 2026-11-26; their steps lived only in the task panel and were not written down). Not
backfilled (Andy, 2026-11-27).
