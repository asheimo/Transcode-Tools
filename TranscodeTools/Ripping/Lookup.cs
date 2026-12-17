// ============================================================
// Lookup.cs
// ------------------------------------------------------------
// The lookup sources behind Rip mode's Find (ripping item 7 part 2,
// Andy 2026-12-08): TMDB (Tmdb.cs) and TheTVDB (Tvdb.cs). Find searches
// the first active source in Preferences' order; the pick list offers the
// next active one. Both sources are searched for movies and TV shows. A
// TV show's episodes come from the source it was picked from.
//
// A source is active when it is ticked and has a key (LookupSourceSetting,
// AppSettings). Each user brings their own keys; they are kept in
// settings.json beside the exe, never in the repo.
// ============================================================

namespace TranscodeTools;

// One search result: the match it becomes when picked, whether it is a
// movie or a TV show, and its plot, to tell same-named results apart.
public sealed record LookupResult(MediaMatch Match, MediaKind Kind, string Overview);

// A search or read that could not be made. The message is shown to the
// user, so it says what happened in plain words and names the source.
// KeyRefused marks the site turning the key down, which Preferences' Set
// reports in its own words.
public sealed class LookupException(string message, bool keyRefused = false) : Exception(message)
{
    public bool KeyRefused { get; } = keyRefused;
}

public static class Lookup
{
    public static string Label(MatchSource source) => source == MatchSource.Tvdb ? "TheTVDB" : "TMDB";

    // The site each source's credit links to.
    public static string Site(MatchSource source) =>
        source == MatchSource.Tvdb ? "https://thetvdb.com" : "https://www.themoviedb.org";

    // Movies and TV shows matching `query`, or movies alone (a Multiple
    // Titles row), in the source's order. Throws LookupException.
    public static Task<List<LookupResult>> SearchAsync(LookupSourceSetting source, string query, bool moviesOnly) =>
        source.Source == MatchSource.Tvdb
            ? Tvdb.SearchAsync(source.Key.Trim(), query, moviesOnly)
            : moviesOnly
                ? Tmdb.SearchMovieAsync(source.Key.Trim(), query)
                : Tmdb.SearchAsync(source.Key.Trim(), query);

    // Asks the site whether it accepts the key: Preferences' Set (Andy,
    // 2026-12-08). Throws LookupException, KeyRefused when it doesn't.
    public static Task VerifyAsync(MatchSource source, string key) =>
        source == MatchSource.Tvdb ? Tvdb.VerifyAsync(key) : Tmdb.VerifyAsync(key);

    // Every episode of the show, Specials (season 0) included, from the
    // source it was picked from. Throws LookupException.
    public static Task<List<TvEpisode>> EpisodesAsync(LookupSourceSetting source, int showId) =>
        source.Source == MatchSource.Tvdb
            ? Tvdb.EpisodesAsync(source.Key.Trim(), showId)
            : Tmdb.EpisodesAsync(source.Key.Trim(), showId);

    // The show's DVD order, disc by disc: TheTVDB only (TMDB has none);
    // empty when the show has none. Throws LookupException.
    public static Task<List<DvdPlace>> DvdOrderAsync(LookupSourceSetting source, int showId) =>
        source.Source == MatchSource.Tvdb
            ? Tvdb.DvdOrderAsync(source.Key.Trim(), showId)
            : Task.FromResult(new List<DvdPlace>());
}
