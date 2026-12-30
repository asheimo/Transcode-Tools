// ============================================================
// DiscRecord.cs
// ------------------------------------------------------------
// The per-disc record: everything the info stage and naming learn
// about one disc. It is the ripping "config" -- saved as
// <Backup>\Rip\<DISC>\disc.json (see DiscStore) and reloaded on the
// next run, the way Remux and Transcode keep their settings files.
// Apply in the title list saves the names to it.
//
// A DVD's titles come from its title table (the IFO), filled in by
// MakeMKV's info run; a Blu-ray's titles come from MakeMKV's info
// run alone, one per title it lists, keyed by the playlist it was
// built from. Records saved before this layout carry extra fields
// (menu screens, button targets, the old CompositeOf/Flags play-all
// guess); they are ignored on load. Records of schema 1 held the match
// as "Tmdb"; DiscStore converts them when they are read.
// ============================================================

using System.Text.Json.Serialization;

namespace TranscodeTools;

public sealed class DiscRecord
{
    // Bumped when the record's shape changes in a way old records
    // need converting for (DiscStore.Convert). 2: the match is "Match",
    // with its source (2026-12-08; was "Tmdb").
    public const int CurrentSchema = 2;
    public int SchemaVersion { get; set; } = CurrentSchema;

    // Volume label, e.g. "THE_CENTENNIAL", or the name given with Rename at
    // Backup when the label was already used (BackupNameDialog). Also the
    // folder name under Rip\ and the backup's name.
    public string Name { get; set; } = "";

    // The backup the record was read from.
    public string SourcePath { get; set; } = "";

    // A Blu-ray (its backup is a BDMV folder); otherwise a DVD.
    public bool BluRay { get; set; }

    public DateTime CreatedUtc { get; set; }

    // Set when the disc is marked complete, cleared by Edit. Only this
    // makes a disc Complete; the app never infers it.
    public bool Complete { get; set; }

    // The name shown above the title list: the movie's name, typed to fix
    // a badly labelled disc. It is what Find searches with and what the
    // main title is named from when there is no match. Null until typed;
    // the list shows the volume label (Name) until then. Changing it
    // renames nothing on disk: the volume label still names the backup,
    // Rip\<DISC>\ and the logs.
    public string? DisplayName { get; set; }

    // The disc holds more than one movie (a double feature): each main
    // title is named and matched on its own (TitleRecord.MovieName and
    // TitleRecord.Match), and only Main title is offered as a type.
    public bool MultipleTitles { get; set; }

    // The movie or show picked with Find for DisplayName, from TMDB or
    // TheTVDB. Null when no match was picked; the main title is then named
    // from DisplayName alone.
    public MediaMatch? Match { get; set; }

    // Movie or TV show, settled by Find: the kind of the match picked, or
    // the kind chosen on Find's "No match" line. Null until then, and
    // naming waits for it (Andy, 2026-11-27: Find before any naming; F-T1).
    // A record saved before this field with a match reads as a movie,
    // since Find searched movies only then (DiscIdentity).
    public MediaKind? Kind { get; set; }

    // A TV disc's show, every episode its source lists for it, Specials (season
    // 0) included: read when the show is picked on Find and saved with it,
    // so naming works offline and doesn't change under the user; Find again
    // refreshes it (Andy, 2026-11-27; G-T1). Empty on a movie, and on a TV
    // disc with no match.
    public List<TvEpisode> Episodes { get; set; } = new();

    // A TV disc's season, chosen on Find right after the show (or after No
    // match): its episodes are offered from it and its extras rip into its
    // folder. 0 is Specials, for a bonus disc. Null on a movie, on a TV
    // disc until chosen (Andy, 2026-11-30; I-T2), and on a disc that spans
    // seasons.
    public int? Season { get; set; }

    // Season is a season of TheTVDB's DVD order, not of its aired order:
    // chosen on Find for a show with a DVD order (Andy, 2026-12-09). Its
    // Episode rows offer that DVD season's episodes, each still named and
    // filed by its aired season; its extras rip into the folder numbered
    // like the DVD season ("DVD Season 3" -> Season 03).
    public bool SeasonIsDvd { get; set; }

    // A TV disc holding episodes from more than one season (a collection
    // grouped by character, like Looney Tunes): no season is chosen, its
    // episodes are offered from every season, each rips into its own
    // season's folder, and its extras into the show's folder. Set on Find
    // from the box in its list, whose answer the show's entry in
    // Preferences' "Discs that span multiple seasons" remembers; kept here
    // so a later change to that list doesn't change a disc already named
    // (Andy, 2026-12-08/09, ripping item 7 part 3).
    public bool SpansSeasons { get; set; }

    // A TV disc matched on TheTVDB: the show's DVD order, read on Find with
    // its episodes (Andy, 2026-12-09, ripping item 7 part 4). On a disc that
    // spans seasons (a collection TheTVDB keeps disc by disc, Looney Tunes'
    // Golden Collection) naming narrows each Episode row to the disc its
    // other rows' episodes are on; on any other disc the season is chosen
    // from the DVD seasons (SeasonIsDvd). Empty for a show TheTVDB has no
    // DVD order for, and on a TMDB match (TitleNaming.EpisodeChoices).
    public List<DvdPlace> DvdOrder { get; set; } = new();

    // The DVD order's disc the named episodes are on, saved by Apply; null
    // with no DVD order or no episode on it.
    public int? DvdDisc { get; set; }

    public List<TitleRecord> Titles { get; set; } = new();
}

// A movie or TV show picked with Find: where it came from, its id there,
// and for a show its name and the year of its first air date. Year is ""
// when the source has no date for it. Whether it is a movie or a show is
// DiscRecord.Kind. TmdbId: a movie found on TheTVDB carries the TMDB id
// its TheTVDB record lists, for its folder's tag; null when it has none,
// and on any TMDB match (Id is already TMDB's). Read: when the source was
// asked, so the user can see how old the saved data is (TMDB's terms
// allow keeping it 6 months; the user deletes or refreshes it, Andy,
// 2026-12-08); null on a match saved before it was recorded.
public sealed record MediaMatch(MatchSource Source, int Id, string Title, string Year,
                                int? TmdbId = null, DateTime? Read = null)
{
    // The source's name as the app shows it. Worked out, not saved.
    [JsonIgnore]
    public string SourceLabel => Lookup.Label(Source);

    // The Plex tag naming the match, by kind: a show's folder takes its
    // source's id ({tmdb-N} or {tvdb-N}); a movie's takes a TMDB id only
    // ({tvdb-N} is never put on a movie), so a TheTVDB movie with no TMDB
    // id gets no tag (Andy, 2026-12-08).
    public string TagFor(MediaKind kind) =>
        kind == MediaKind.Tv
            ? (Source == MatchSource.Tvdb ? $"{{tvdb-{Id}}}" : $"{{tmdb-{Id}}}")
            : Source == MatchSource.Tmdb ? $"{{tmdb-{Id}}}"
            : TmdbId is int tmdb ? $"{{tmdb-{tmdb}}}"
            : "";

    // "read 2026-12-08", or "read: unknown" for a match saved before the
    // date was recorded.
    [JsonIgnore]
    public string ReadLabel => Read is { } read ? $"read {read:yyyy-MM-dd}" : "read: unknown";
}

// Where a match came from. Saved by name in disc.json.
public enum MatchSource { Tmdb, Tvdb }

public enum MediaKind { Movie, Tv }

// One episode of a show as its source lists it. Season 0 is Specials.
public sealed record TvEpisode(int Season, int Episode, string Title);

// An episode's place in TheTVDB's DVD order: the disc (TheTVDB's DVD
// season) and its position on it, and the episode it is in aired order.
public sealed record DvdPlace(int Disc, int Position, int Season, int Episode);

// One title: from the DVD's title table, or one MakeMKV lists on a
// Blu-ray, plus what MakeMKV's info run and naming add.
public sealed class TitleRecord
{
    // DVD: the global title number from TT_SRPT, which is the number VLC
    // gives a pick. Blu-ray: MakeMKV's title number plus one.
    public int Number   { get; set; }

    // DVD: a title MakeMKV leaves chapters out of, or lists more than once,
    // is listed in parts, a record each with the same Number (DvdParts): the
    // part's number from 1, and the title's chapters in it. 0 and empty for
    // a whole title.
    public int       Part         { get; set; }
    public List<int> PartChapters { get; set; } = new();

    // The number the user sees: "3", or "3.2" for a part.
    [JsonIgnore]
    public string Label => Part == 0 ? $"{Number}" : $"{Number}.{Part}";

    // A part MakeMKV doesn't list by itself: ripped by asking it for the
    // part's chapters (MakeMkvRip).
    [JsonIgnore]
    public bool IsLeftOut => Part > 0 && MakeMkvTitle == null;

    public int Vts      { get; set; }   // DVD: title set it lives in
    public int VtsTitle { get; set; }   // DVD: title number inside that set
    public int Angles   { get; set; }

    // The disc's own chapter count: TT_SRPT on a DVD, the playlist's
    // chapters by mkvmerge on a Blu-ray. 0 when there is none to read.
    public int Chapters { get; set; }

    // From MakeMKV's info run
    public int?   MakeMkvTitle { get; set; }        // MakeMKV's own title number, what `mkv` takes
    public string? Playlist    { get; set; }        // TINFO field 16, e.g. "00800.mpls" or "50201.m2ts"
    public string Duration     { get; set; } = "";  // "h:mm:ss" as MakeMKV prints it
    public int    Seconds      { get; set; }
    public string Segments     { get; set; } = "";  // TINFO field 26, e.g. "1-5,6-9"
    public long   SourceBytes  { get; set; }        // TINFO field 11: title size on the disc
    // TINFO field 27: the name MakeMKV gives this title's rip. A part it
    // left out has none from it, and "title 3.2" stands in.
    public string? RipName     { get; set; }
    // The first video stream's size, SINFO field 19 ("1920x1080"). Rip Disc
    // checks with it, before ripping, whether a main title's labelled file
    // is already there; null on a record from before 2026-12-22.
    public string? VideoSize   { get; set; }

    // Blu-ray: some playlist on the disc plays this title, and the playlist
    // made of exactly this title: the one MakeMKV built it from, or for a
    // title MakeMKV built from a clip, the playlist of that clip alone
    // (null when the clip is only played inside longer playlists). See
    // MakeMkvInfo. A title no playlist plays is hidden from the list.
    public bool    OnPlaylist   { get; set; }
    public string? DiscPlaylist { get; set; }

    // The info run's check passed: MakeMKV's chapter count against the
    // disc's own, or for a Blu-ray title built from a clip, its runtime
    // against its own playlist's.
    public bool Verified { get; set; }

    // The other titles this title plays in full. Blu-ray: every clip of
    // each one's own playlist is among this one's clips (MakeMkvInfo.
    // RecordContents). DVD: every playing cell of each one is among this
    // one's, in the same title set (DiscTitles.ReadDvd). A recorded fact,
    // not a verdict: a Play All holds its episodes, and a scene with a
    // shared tail clip holds that clip's title too. The TV pick rule reads
    // it.
    public List<int> Contains { get; set; } = new();

    // Set when MakeMKV's info run skipped this title as a copy of another
    // (MSG 3027): the number of the title it kept in its place. A pick of
    // this title lands on the kept title's row. Null for a title MakeMKV
    // did not skip.
    public int? SameAs { get; set; }

    // Set by Rip Disc's rip (MakeMkvRip). FileName is the ripped file's
    // full path, under its Plex name in its movie folder; null until the
    // title has ripped. RipError is why its last rip failed; null when it
    // has not failed.
    public string? FileName  { get; set; }
    public long    FileBytes { get; set; }  // the ripped file's size
    public string? RipError  { get; set; }

    // The title's finished rip, checked, in Ripping\ until the rip has been
    // through the disc's every title (MakeMkvRip); null once it is in place.
    // It outlives a cancelled rip, and the size tells whether it still holds.
    public string? WaitingFile  { get; set; }
    public long    WaitingBytes { get; set; }

    public string Note { get; set; } = "";

    // The name given in naming, without ".mkv", an extra's Plex suffix
    // included ("Making Of-featurette"). Empty until named.
    public string Name { get; set; } = "";

    // On a Multiple Titles disc only: this main title's own movie name and
    // match, in place of the disc's DisplayName and Match.
    public string?     MovieName { get; set; }
    public MediaMatch? Match     { get; set; }

    // On a TV disc, an Episode or Special: its season (0 for a special),
    // number and title, as picked from the show's episodes or typed. The
    // title rips into that season's folder. Null for any other title.
    public TvEpisode? Episode { get; set; }
}
