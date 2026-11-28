// ============================================================
// Tmdb.cs
// ------------------------------------------------------------
// The searches behind Rip mode's Find button, on TMDB's API
// (https://developer.themoviedb.org): movies and TV shows together for a
// disc's name (SearchAsync), movies alone for a main title's own name on
// a Multiple Titles disc (SearchMovieAsync). It uses the user's own API Read
// Access Token from Preferences, sent in the Authorization header
// rather than in the address, so it never appears in a URL or a log.
// The token lives in settings.json under %AppData%, never in the repo.
//
// TMDB's terms ask for their notice in the app; it is in the About box.
// ============================================================

using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TranscodeTools;

// One search result: the match it becomes when picked, whether it is a
// movie or a TV show, and its plot, to tell same-named results apart.
public sealed record TmdbResult(TmdbMatch Match, MediaKind Kind, string Overview);

public sealed class TmdbException(string message) : Exception(message);

public static class Tmdb
{
    private const string SearchMovieUrl = "https://api.themoviedb.org/3/search/movie";
    private const string SearchMultiUrl = "https://api.themoviedb.org/3/search/multi";

    // One client for the app's life, as HttpClient is meant to be used.
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    // Movies matching `query`, in TMDB's order. Throws TmdbException with a
    // message for the user when the search can't be made.
    public static async Task<List<TmdbResult>> SearchMovieAsync(string token, string query, CancellationToken cancel = default)
    {
        var page = await SearchPageAsync(SearchMovieUrl, token, query, cancel);
        return (page?.Results ?? new())
            .Select(r => Result(r, MediaKind.Movie))
            .ToList();
    }

    // Movies and TV shows matching `query`, in TMDB's order (its multi
    // search, which also returns people; they are dropped). Throws
    // TmdbException like SearchMovieAsync.
    public static async Task<List<TmdbResult>> SearchAsync(string token, string query, CancellationToken cancel = default)
    {
        var page = await SearchPageAsync(SearchMultiUrl, token, query, cancel);
        return (page?.Results ?? new())
            .Where(r => r.MediaType is "movie" or "tv")
            .Select(r => Result(r, r.MediaType == "tv" ? MediaKind.Tv : MediaKind.Movie))
            .ToList();
    }

    // A movie's title and release date, or a show's name and first air date.
    private static TmdbResult Result(SearchResult r, MediaKind kind) =>
        kind == MediaKind.Tv
            ? new(new TmdbMatch(r.Id, r.Name ?? "", YearOf(r.FirstAirDate)), kind, r.Overview?.Trim() ?? "")
            : new(new TmdbMatch(r.Id, r.Title ?? "", YearOf(r.ReleaseDate)), kind, r.Overview?.Trim() ?? "");

    private static async Task<SearchPage?> SearchPageAsync(string searchUrl, string token, string query, CancellationToken cancel)
    {
        var url = $"{searchUrl}?query={Uri.EscapeDataString(query)}&include_adult=false&page=1";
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
            throw new TmdbException($"TMDB could not be reached: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new TmdbException("TMDB did not answer in time.");
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                throw new TmdbException("TMDB refused the token. Check the TMDB Read Access Token in Preferences.");
            if (!response.IsSuccessStatusCode)
                throw new TmdbException($"TMDB answered {(int)response.StatusCode} {response.ReasonPhrase}.");

            var json = await response.Content.ReadAsStringAsync(cancel);
            try
            {
                return JsonSerializer.Deserialize<SearchPage>(json);
            }
            catch (JsonException ex)
            {
                throw new TmdbException($"TMDB's answer could not be read: {ex.Message}");
            }
        }
    }

    // "2002-04-16" -> "2002"; "" when TMDB has no date.
    private static string YearOf(string? date) =>
        date is { Length: >= 4 } && date[..4].All(char.IsDigit) ? date[..4] : "";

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
