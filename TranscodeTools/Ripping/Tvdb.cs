// ============================================================
// Tvdb.cs
// ------------------------------------------------------------
// TheTVDB's side of Rip mode's Find (Lookup.cs), on its v4 API
// (https://thetvdb.github.io/v4-api/), ripping item 7 part 2 (Andy,
// 2026-12-08). TheTVDB has shows TMDB lacks, such as the classic Looney
// Tunes shorts (series 72514, seasons named by year).
//
//   Login     POST /login with the user's key gives a bearer token. It is
//             kept in memory for the app session and fetched again once
//             when TheTVDB refuses it (tokens last about a month).
//   Search    /search?query=..., shows and movies (other kinds - people,
//             lists, companies - are dropped); movies only with
//             type=movie. A movie's TMDB id comes from the result's own
//             remote ids ("TheMovieDB.com"), for its folder's {tmdb-N}.
//   Episodes  /series/{id}/episodes/default/eng, aired order, 500 a page,
//             followed page by page.
//   DVD order /series/{id}/episodes/dvd/eng the same way, joined to the
//             aired order by episode id (measured 2026-12-09: all 413 of
//             Looney Tunes' DVD entries are aired-order episodes). Its
//             season 0 is no disc and is left out (part 4).
//
// Names and plots are taken in English: the search's "eng" translation,
// and the episode list's /eng form. Without it a show's own language
// comes back (SPY x FAMILY's episodes in Japanese, measured 2026-12-08);
// TMDB's answers are English by default too.
//
// TheTVDB's terms ask for attribution with a link to TheTVDB.com where
// its data is shown: Find's pick list names it, and the About box.
// ============================================================

using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TranscodeTools;

public static class Tvdb
{
    private const string BaseUrl  = "https://api4.thetvdb.com/v4";
    private const string Language = "eng";

    private const string TmdbRemoteSource = "TheMovieDB.com";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    // The token for the key it was issued to, for the app session. Used on
    // the UI thread only (Find, and Set in Preferences).
    private static string? _tokenKey;
    private static string? _token;

    // Shows and movies matching `query`, or movies alone, in TheTVDB's order.
    public static async Task<List<LookupResult>> SearchAsync(string key, string query, bool moviesOnly)
    {
        var url  = $"{BaseUrl}/search?query={Uri.EscapeDataString(query)}" + (moviesOnly ? "&type=movie" : "");
        var page = await GetAsync<SearchPage>(key, url);
        var read = DateTime.Now;
        return (page?.Data ?? new())
            .Where(r => r.Type is "series" or "movie" && int.TryParse(r.TvdbId, out _))
            .Select(r =>
            {
                var kind = r.Type == "series" ? MediaKind.Tv : MediaKind.Movie;
                var tmdb = kind == MediaKind.Movie ? TmdbIdOf(r) : null;
                var name = Translation(r.Translations) ?? r.Name ?? "";
                var plot = Translation(r.Overviews) ?? r.Overview ?? "";
                return new LookupResult(
                    new MediaMatch(MatchSource.Tvdb, int.Parse(r.TvdbId!), name.Trim(), r.Year?.Trim() ?? "", tmdb, read),
                    kind, plot.Trim());
            })
            .ToList();
    }

    // Every episode of the show in aired order, Specials (season 0) included.
    public static async Task<List<TvEpisode>> EpisodesAsync(string key, int seriesId) =>
        (await ReadOrderAsync(key, seriesId, "default"))
            .Select(e => new TvEpisode(e.SeasonNumber, e.Number, e.Name?.Trim() ?? ""))
            .OrderBy(e => e.Season).ThenBy(e => e.Episode)
            .ToList();

    // The show's DVD order, each entry's disc and position with the episode
    // it is in aired order; empty when TheTVDB has no DVD order for it.
    public static async Task<List<DvdPlace>> DvdOrderAsync(string key, int seriesId)
    {
        var dvd = await ReadOrderAsync(key, seriesId, "dvd");
        if (dvd.Count == 0) return new();
        var aired = (await ReadOrderAsync(key, seriesId, "default"))
            .GroupBy(e => e.Id)
            .ToDictionary(g => g.Key, g => g.First());
        return dvd
            .Where(e => e.SeasonNumber > 0 && aired.ContainsKey(e.Id))
            .Select(e => new DvdPlace(e.SeasonNumber, e.Number, aired[e.Id].SeasonNumber, aired[e.Id].Number))
            .OrderBy(p => p.Disc).ThenBy(p => p.Position)
            .ToList();
    }

    // Every entry of one of the show's orders ("default" is aired order),
    // followed page by page.
    private static async Task<List<EpisodeDetails>> ReadOrderAsync(string key, int seriesId, string order)
    {
        var episodes = new List<EpisodeDetails>();
        string? url = $"{BaseUrl}/series/{seriesId}/episodes/{order}/{Language}?page=0";
        while (url != null)
        {
            var page = await GetAsync<EpisodePage>(key, url);
            episodes.AddRange(page?.Data?.Episodes ?? new());
            url = page?.Links?.Next;
        }
        return episodes;
    }

    private static string? Translation(Dictionary<string, string>? texts) =>
        texts != null && texts.TryGetValue(Language, out var text) && !string.IsNullOrWhiteSpace(text) ? text : null;

    private static int? TmdbIdOf(SearchResult r) =>
        r.RemoteIds?.FirstOrDefault(id => id.SourceName == TmdbRemoteSource) is { } remote &&
        int.TryParse(remote.Id, out var tmdb) ? tmdb : null;

    // A GET with the session's token, logging in first when there is none
    // for this key, and once more when TheTVDB refuses the token it has.
    private static async Task<T?> GetAsync<T>(string key, string url)
    {
        if (_token == null || _tokenKey != key)
            await LoginAsync(key);

        using (var first = await SendAsync(HttpMethod.Get, url, content: null, authorize: true))
        {
            if (first.StatusCode != HttpStatusCode.Unauthorized)
                return await ReadAsync<T>(first);
        }

        await LoginAsync(key);
        using var second = await SendAsync(HttpMethod.Get, url, content: null, authorize: true);
        if (second.StatusCode == HttpStatusCode.Unauthorized)
            throw new LookupException("TheTVDB refused the key. Check the TheTVDB key in Preferences → Rip.", keyRefused: true);
        return await ReadAsync<T>(second);
    }

    // Whether TheTVDB accepts the key: a login with it. A good key keeps
    // its token for Find.
    public static Task VerifyAsync(string key) => LoginAsync(key);

    private static async Task LoginAsync(string key)
    {
        _token = _tokenKey = null;
        using var response = await SendAsync(HttpMethod.Post, $"{BaseUrl}/login",
            JsonContent.Create(new LoginRequest { ApiKey = key }), authorize: false);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new LookupException("TheTVDB refused the key. Check the TheTVDB key in Preferences → Rip.", keyRefused: true);

        var login = await ReadAsync<LoginAnswer>(response);
        if (string.IsNullOrEmpty(login?.Data?.Token))
            throw new LookupException("TheTVDB gave no token for the key.");
        _token    = login.Data.Token;
        _tokenKey = key;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, HttpContent? content, bool authorize)
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (authorize)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        try
        {
            return await Http.SendAsync(request);
        }
        catch (HttpRequestException ex)
        {
            throw new LookupException($"TheTVDB could not be reached: {ex.Message}");
        }
        catch (TaskCanceledException)
        {
            throw new LookupException("TheTVDB did not answer in time.");
        }
    }

    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new LookupException($"TheTVDB answered {(int)response.StatusCode} {response.ReasonPhrase}.");
        var json = await response.Content.ReadAsStringAsync();
        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException ex)
        {
            throw new LookupException($"TheTVDB's answer could not be read: {ex.Message}");
        }
    }

    private sealed class LoginRequest
    {
        [JsonPropertyName("apikey")] public string ApiKey { get; set; } = "";
    }

    private sealed class LoginAnswer
    {
        [JsonPropertyName("data")] public LoginData? Data { get; set; }
    }

    private sealed class LoginData
    {
        [JsonPropertyName("token")] public string? Token { get; set; }
    }

    private sealed class SearchPage
    {
        [JsonPropertyName("data")] public List<SearchResult>? Data { get; set; }
    }

    private sealed class SearchResult
    {
        [JsonPropertyName("tvdb_id")]      public string? TvdbId       { get; set; }
        [JsonPropertyName("type")]         public string? Type         { get; set; }
        [JsonPropertyName("name")]         public string? Name         { get; set; }
        [JsonPropertyName("year")]         public string? Year         { get; set; }
        [JsonPropertyName("overview")]     public string? Overview     { get; set; }
        [JsonPropertyName("translations")] public Dictionary<string, string>? Translations { get; set; }
        [JsonPropertyName("overviews")]    public Dictionary<string, string>? Overviews    { get; set; }
        [JsonPropertyName("remote_ids")]   public List<RemoteId>? RemoteIds { get; set; }
    }

    private sealed class RemoteId
    {
        [JsonPropertyName("id")]         public string? Id         { get; set; }
        [JsonPropertyName("sourceName")] public string? SourceName { get; set; }
    }

    private sealed class EpisodePage
    {
        [JsonPropertyName("data")]  public EpisodeData? Data  { get; set; }
        [JsonPropertyName("links")] public PageLinks?   Links { get; set; }
    }

    private sealed class EpisodeData
    {
        [JsonPropertyName("episodes")] public List<EpisodeDetails>? Episodes { get; set; }
    }

    private sealed class EpisodeDetails
    {
        [JsonPropertyName("id")]           public int     Id           { get; set; }
        [JsonPropertyName("seasonNumber")] public int     SeasonNumber { get; set; }
        [JsonPropertyName("number")]       public int     Number       { get; set; }
        [JsonPropertyName("name")]         public string? Name         { get; set; }
    }

    private sealed class PageLinks
    {
        [JsonPropertyName("next")] public string? Next { get; set; }
    }
}
