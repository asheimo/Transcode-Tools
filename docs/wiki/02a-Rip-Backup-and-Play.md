# Rip: Back Up and Play a Disc

Rip mode takes a DVD or Blu-ray from the drive to properly named files that Remux can read. This page covers the first half: backing the disc up and playing it. [Find, Name and Rip](02b-Rip-Find-Name-and-Rip) covers the rest.

The whole job in order:

1. **Back up** the disc to your hard drive. After this you don't need the disc any more.
2. **Load** the backup in the player and use the disc's own menus to see which title is which.
3. **Find** the movie or show on TMDB or TheTVDB.
4. **Name** the titles you want to keep.
5. **Rip Disc**. Only the named titles are ripped.

You need MakeMKV and MKVToolNix installed. The app looks for both when you set a folder in Rip mode. See [Tool Paths](06a-Preferences-Tool-Paths).

## The two folders

- **Backup Directory** is Rip's working folder. Disc backups go here, and they are big: up to about 8 GB for a DVD, 50 GB for a Blu-ray and 100 GB for a 4K disc.
- **Output Directory** is where the ripped, named files go. It is also the folder you give Remux as its Input.

Inside the Backup Directory the app makes these folders:

| Folder | What's in it |
|---|---|
| `ISO\` | Disc backups you are still working on |
| `Rip\<disc>\` | What the app knows about each disc: its titles, names and match |
| `Completed\` | Backups of finished discs |
| `Logs\<disc>\` | Each disc's logs |

## Back up a disc

The box on the left lists your optical drives. Put a disc in and click **Backup** on its row. The row fills with green as the backup runs, and the button becomes **Cancel**. When it finishes, the button becomes **Eject**.

- The backup needs free space of 1¼ times the size of the disc. If there isn't enough, the app says so before it starts.
- With more than one drive you can back up several discs at once.
- To take a disc out at any other time, right-click its drive and choose **Eject**.
- For a stack of discs, [Preferences](06f-Preferences-Rip#automatic-backup-and-eject) can start each backup when you put a disc in and eject it when it's done.
- Windows can go to sleep during a long backup. See [Before a long job](01-Quick-Start#before-a-long-job).
- A failed backup turns the row red, and its button becomes **Log**.
- If the app closes during a backup, it [offers to start it over](08-Logging-and-Troubleshooting#the-app-closed-before-a-job-finished) the next time you start it.

**If the disc's name is already used**, the app asks what to do. Many discs in a box set have the same name. **Rename** lets you give this one its own name, **Overwrite** replaces the old backup, and **Cancel** does nothing.

When the backup is done, the disc appears in the list on the right, and the app reads its titles. That can take a few minutes. You can back up the next disc meanwhile.

## The disc list

The list on the right has every disc in the Backup Directory. Each row shows what is happening to the disc, and one button:

- **Load Disc** plays the disc in the player and lists its titles below.
- **Stop** stops it.
- **Cancel** shows while the app is reading or ripping the disc.

A red row means something failed. The reason is on the row, with a link beside it to the disc's log or output.

From the keyboard, **Alt+D** goes to the list, the **up and down arrows** choose a disc, and **Enter** loads or stops it. Enter never cancels a rip.

Right-click a disc for **Show Output**, **View Log**, **Open Folder in Explorer** and **Cancel**.

## Play the disc

Click **Load Disc**. The disc starts in the player, as it would in a DVD or Blu-ray player. The app skips what it can of the warnings and trailers on the way to the menu.

The player takes the **keyboard only**:

- **Arrow keys** move around the menu.
- **Enter** chooses.

If the keys stop working, click the player once, or press **Tab**. Its border is green while it is selected, and stays green when you switch to another program.

**Choose a title from the disc's menu.** The disc goes back to its menu, a **Played** box tells you which title it was, and that title's row is selected in the list below. That is how you find out that title 14 is the deleted scene and title 22 is the trailer. On a TV disc that has been through Find, closing the box also opens the title's name, ready for you to choose its episode.

The player has no sound. It is there to show you what each title is. To watch or listen to a finished file, use **Play** in Remux mode.

### Discs that need Java

Some Blu-rays have menus written in Java. If one of them needs Java and the app can't find it, a box says so when you load the disc. The disc still plays, but without its menus, so you can't choose titles from them. You can still name and rip from the list.

**Get Java** in that box opens the download page. Install the 64-bit Java runtime (JRE), then restart Transcode Tools.

## What's next

- **[Find, Name and Rip](02b-Rip-Find-Name-and-Rip)**
- **[Lookup Keys](02c-Lookup-Keys)**: get a TMDB or TheTVDB key, which Find needs.
