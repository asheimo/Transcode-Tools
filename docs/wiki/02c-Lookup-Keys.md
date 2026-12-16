# Lookup Keys: TMDB and TheTVDB

Rip mode's **Find** looks movies and shows up on two websites, [TMDB](https://www.themoviedb.org) and [TheTVDB](https://thetvdb.com). Each wants you to use a key of your own. One is enough to start with, and TMDB's is the easier one to get.

## Get a TMDB key

1. Make a free account on [themoviedb.org](https://www.themoviedb.org) and log in.
2. Open your account's **Settings**, then **API**.
3. Ask for a key, accept the terms and fill in the form.
4. Copy the **API Read Access Token**. It is the long one. The shorter "API Key" on the same page won't work here.

## Get a TheTVDB key

TheTVDB is worth having for older shows and for discs that follow a show's DVD order.

1. Make a free account on [thetvdb.com](https://thetvdb.com) and log in.
2. Open your **Dashboard**, then **API Keys**, and create a v4 key.
3. Choose the licensed kind, which is free with attribution for small projects. Don't choose End-User Subscriptions: those keys also need a PIN, and Transcode Tools has nowhere to enter one.
4. Copy the key. TheTVDB may have to approve it before it works, and emails you when it has.

## Add the key to the app

1. Open **File → Preferences**, then the **Rip** tab.
2. Under **Lookup sources**, paste the key into that site's row and click **Set**. The app asks the site whether the key is good and tells you.
3. Tick the row to use it.
4. Click **OK**.

Find searches the first ticked row. **Up** and **Down** change the order.

Keys are saved in `settings.json`, beside `TranscodeTools.exe`. Take that file out before you give anyone a copy of the folder.

## How long the information may be kept

What Find reads is saved with each disc, in `Rip\<disc>\disc.json` in the Backup Directory. The line above the title list shows when it was read.

TMDB doesn't allow its information to be kept for more than 6 months. Within that time, either click Find again to refresh it, or delete the disc's record.

This program uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB. Metadata provided by [TheTVDB](https://thetvdb.com).
