// ============================================================
// Tmdb.cs
// ------------------------------------------------------------
// The movie search behind Rip mode's Find button, on TMDB's API
// (https://developer.themoviedb.org). It uses the user's own API Read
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

// One search result: the match it becomes when picked, and its plot, to
// tell same-named movies apart.
public sealed record TmdbResult(TmdbMatch Match, string Overview);

public sealed class TmdbException(string message) : Exception(message);

public static class Tmdb
{
    private const string SearchMovieUrl = "https://api.themoviedb.org/3/search/movie";

    // One client for the app's life, as HttpClient is meant to be used.
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    // Movies matching `query`, in TMDB's order. Throws TmdbException with a
    // message for the user when the search can't be made.
    public static async Task<List<TmdbResult>> SearchMovieAsync(string token, string query, CancellationToken cancel = default)
    {
        var url = $"{SearchMovieUrl}?query={Uri.EscapeDataString(query)}&include_adult=false&page=1";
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
            SearchPage? page;
            try
            {
                page = JsonSerializer.Deserialize<SearchPage>(json);
            }
            catch (JsonException ex)
            {
                throw new TmdbException($"TMDB's answer could not be read: {ex.Message}");
            }

            return (page?.Results ?? new())
                .Select(r => new TmdbResult(
                    new TmdbMatch(r.Id, r.Title ?? "", YearOf(r.ReleaseDate)),
                    r.Overview?.Trim() ?? ""))
                .ToList();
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
        [JsonPropertyName("id")]           public int     Id          { get; set; }
        [JsonPropertyName("title")]        public string? Title       { get; set; }
        [JsonPropertyName("release_date")] public string? ReleaseDate { get; set; }
        [JsonPropertyName("overview")]     public string? Overview    { get; set; }
    }
}
