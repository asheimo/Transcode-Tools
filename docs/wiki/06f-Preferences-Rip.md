# Preferences: Rip

The settings for [Rip mode](02a-Rip-Backup-and-Play).

## Automatic backup and eject

Both are off to start with.

- **Start backups automatically when a disc is inserted**: in Rip mode, a disc is backed up as soon as you put it in. If you haven't chosen a Backup Directory yet, the app asks for one and starts the backup once you have. A disc that was already in the drive when you opened the app or switched to Rip waits for you to click **Backup**. If a disc's name is already used, the app still asks what to do. If you cancel a backup, it doesn't start again until you click **Backup** or put the disc in again.
- **Eject the disc when its backup completes**: a disc whose backup failed or was cancelled stays in the drive.

## Extras types offered when naming

Plex has eight kinds of extras. Untick the ones you never use, and they are left out of the Type list when you name titles. A title that already has one of them keeps it.

## Lookup sources

The sites Find searches: TMDB and TheTVDB. [Lookup Keys](02c-Lookup-Keys) explains how to get a key and add it.

- **The tick** turns a site on. It needs a key first.
- **Up** and **Down** change the order. Find searches the first ticked one and offers the other.
- **Set** checks the key with the site and keeps it if the site accepts it.
- **Remove** deletes the key.

## Discs that span multiple seasons

The shows whose discs have episodes from more than one season. You add a show in Find's list, by ticking "This series has episodes from more than one season on a single disc". **Remove** takes it off again. Discs you have already named stay as they are.

## Discs ripped at once

How many discs **Rip Disc** works on at the same time. It starts at 1. A disc over the limit waits as **Queued** and starts by itself when another finishes. Each disc always rips one title at a time.

## Rip settings on other tabs

- **File Management → Disable automatic move of completed folders** also keeps a finished disc's backup in `ISO\`, where it stays in the disc list.
- **Logging → Write Log Files** turns Rip's logs on or off, and **Rip Verbose Logging** adds detail for a disc that won't read or play.
- **Tool Paths** has MakeMKV and mkvmerge.
