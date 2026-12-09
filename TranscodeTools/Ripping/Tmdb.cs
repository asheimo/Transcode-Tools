// ============================================================
// Tmdb.cs
// ------------------------------------------------------------
// TMDB's side of Rip mode's Find (Lookup.cs), on its API
// (https://developer.themoviedb.org): movies and TV shows together for a
// disc's name (SearchAsync), movies alone for a main title's own name on
// a Multiple Titles disc (SearchMovieAsync); and a picked show's
// episodes, every season's, Specials (season 0) included (EpisodesAsync).
// It uses the user's own API Read
// Access Token from Preferences, sent in the Authorization header
// rather than in the address, so it never appears in a URL or a log.
// The token lives in settings.json beside the exe, never in the repo.
//
// TMDB's terms ask for their logo and notice in the app: the About box
// (AboutDialog), and Find's pick list names TMDB with its logo.
// ============================================================

using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TranscodeTools;

public static class Tmdb
{
    private const string SearchMovieUrl = "https://api.themoviedb.org/3/search/movie";
    private const string SearchMultiUrl = "https://api.themoviedb.org/3/search/multi";
    private const string TvUrl          = "https://api.themoviedb.org/3/tv";
    private const string AuthUrl        = "https://api.themoviedb.org/3/authentication";

    // One client for the app's life, as HttpClient is meant to be used.
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    // Movies matching `query`, in TMDB's order. Throws LookupException with a
    // message for the user when the search can't be made.
    public static async Task<List<LookupResult>> SearchMovieAsync(string token, string query, CancellationToken cancel = default)
    {
        var page = await SearchPageAsync(SearchMovieUrl, token, query, cancel);
        return (page?.Results ?? new())
            .Select(r => Result(r, MediaKind.Movie))
            .ToList();
    }

    // Movies and TV shows matching `query`, in TMDB's order (its multi
    // search, which also returns people; they are dropped). Throws
    // LookupException like SearchMovieAsync.
    public static async Task<List<LookupResult>> SearchAsync(string token, string query, CancellationToken cancel = default)
    {
        var page = await SearchPageAsync(SearchMultiUrl, token, query, cancel);
        return (page?.Results ?? new())
            .Where(r => r.MediaType is "movie" or "tv")
            .Select(r => Result(r, r.MediaType == "tv" ? MediaKind.Tv : MediaKind.Movie))
            .ToList();
    }

    // A movie's title and release date, or a show's name and first air date.
    private static LookupResult Result(SearchResult r, MediaKind kind) =>
        kind == MediaKind.Tv
            ? new(new MediaMatch(MatchSource.Tmdb, r.Id, r.Name ?? "", YearOf(r.FirstAirDate), Read: DateTime.Now), kind, r.Overview?.Trim() ?? "")
            : new(new MediaMatch(MatchSource.Tmdb, r.Id, r.Title ?? "", YearOf(r.ReleaseDate), Read: DateTime.Now), kind, r.Overview?.Trim() ?? "");

    // Every episode of the show, season by season in TMDB's order: the show
    // lists its seasons (Specials as season 0, when it has any), then each
    // season is read for its episodes. Throws LookupException like the
    // searches.
    public static async Task<List<TvEpisode>> EpisodesAsync(string token, int showId, CancellationToken cancel = default)
    {
        var show = await GetAsync<ShowDetails>($"{TvUrl}/{showId}", token, cancel);
        var episodes = new List<TvEpisode>();
        foreach (var season in (show?.Seasons ?? new()).OrderBy(s => s.SeasonNumber))
        {
            var detail = await GetAsync<SeasonDetails>($"{TvUrl}/{showId}/season/{season.SeasonNumber}", token, cancel);
            episodes.AddRange((detail?.Episodes ?? new())
                .OrderBy(e => e.EpisodeNumber)
                .Select(e => new TvEpisode(season.SeasonNumber, e.EpisodeNumber, e.Name?.Trim() ?? "")));
        }
        return episodes;
    }

    // Whether TMDB accepts the token: its authentication check answers 200
    // for a good one, 401 otherwise (measured 2026-12-08).
    public static Task VerifyAsync(string token) =>
        GetAsync<JsonElement>(AuthUrl, token, CancellationToken.None);

    private static Task<SearchPage?> SearchPageAsync(string searchUrl, string token, string query, CancellationToken cancel) =>
        GetAsync<SearchPage>($"{searchUrl}?query={Uri.EscapeDataString(query)}&include_adult=false&page=1", token, cancel);

    private static async Task<T?> GetAsync<T>(string url, string token, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(request, cancel);
        }
        catch (HttpRequestException ex)
        {
            throw new LookupException($"TMDB could not be reached: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new LookupException("TMDB did not answer in time.");
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                throw new LookupException("TMDB refused the token. Check the TMDB key in Preferences → Rip.", keyRefused: true);
            if (!response.IsSuccessStatusCode)
                throw new LookupException($"TMDB answered {(int)response.StatusCode} {response.ReasonPhrase}.");

            var json = await response.Content.ReadAsStringAsync(cancel);
            try
            {
                return JsonSerializer.Deserialize<T>(json);
            }
            catch (JsonException ex)
            {
                throw new LookupException($"TMDB's answer could not be read: {ex.Message}");
            }
        }
    }

    // "2002-04-16" -> "2002"; "" when TMDB has no date.
    private static string YearOf(string? date) =>
        date is { Length: >= 4 } && date[..4].All(char.IsDigit) ? date[..4] : "";

    private sealed class ShowDetails
    {
        [JsonPropertyName("seasons")] public List<SeasonSummary>? Seasons { get; set; }
    }

    private sealed class SeasonSummary
    {
        [JsonPropertyName("season_number")] public int SeasonNumber { get; set; }
    }

    private sealed class SeasonDetails
    {
        [JsonPropertyName("episodes")] public List<EpisodeDetails>? Episodes { get; set; }
    }

    private sealed class EpisodeDetails
    {
        [JsonPropertyName("episode_number")] public int     EpisodeNumber { get; set; }
        [JsonPropertyName("name")]           public string? Name          { get; set; }
    }

    private sealed class SearchPage
    {
        [JsonPropertyName("results")] public List<SearchResult>? Results { get; set; }
    }

    private sealed class SearchResult
    {
        [JsonPropertyName("id")]             public int     Id           { get; set; }
        [JsonPropertyName("media_type")]     public string? MediaType    { get; set; }   // multi search only
        [JsonPropertyName("title")]          public string? Title        { get; set; }   // movie
        [JsonPropertyName("release_date")]   public string? ReleaseDate  { get; set; }   // movie
        [JsonPropertyName("name")]           public string? Name         { get; set; }   // TV
        [JsonPropertyName("first_air_date")] public string? FirstAirDate { get; set; }   // TV
        [JsonPropertyName("overview")]       public string? Overview     { get; set; }
    }
}
