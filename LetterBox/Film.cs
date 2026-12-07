using System.Net.Http.Headers;
using System.Text.Json;

namespace LetterBox;

internal sealed record Film(int Id, string Title, string Year, string Poster, string Overview)
{
    internal string OriginalTitle { get; init; } = "";

    public override string ToString()
    {
        string name = string.IsNullOrEmpty(OriginalTitle) || Title.Equals(OriginalTitle, StringComparison.OrdinalIgnoreCase)
            ? Title : $"{Title} / {OriginalTitle}";
        return string.IsNullOrEmpty(Year) ? name : $"{name} ({Year})";
    }
}

internal sealed record TmdbGenre(int Id, string Name);

internal static class Catalog
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(12)
    };
    private static readonly Film[] Samples =
    [
        new(27205, "Inception", "2010", "", "Bir ekip, rüya katmanları arasında bir fikri yerleştirmeye çalışır."),
        new(157336, "Interstellar", "2014", "", "Bir pilot insanlığa yeni bir yuva aramak için Dünya'dan ayrılır."),
        new(129, "Ruhların Kaçışı", "2001", "", "Chihiro ailesini kurtarabilmek için ruhların dünyasında çalışmaya başlar."),
        new(550, "Dövüş Kulübü", "1999", "", "Bir adam gizli bir dövüş kulübü kurar."),
        new(603, "The Matrix", "1999", "", "Bir yazılımcı yaşadığı dünyanın doğasını sorgular.")
    ];

    private static List<TmdbGenre>? _cachedGenres;
    private static readonly Dictionary<int, string?> _backdropPathCache = new();

    internal static string? Token => Environment.GetEnvironmentVariable("TMDB_READ_TOKEN", EnvironmentVariableTarget.User)
                               ?? Environment.GetEnvironmentVariable("TMDB_READ_TOKEN");

    internal static bool Online => !string.IsNullOrWhiteSpace(Token);

    internal static async Task<(List<Film> Films, int Pages)> Search(string query, CancellationToken cancellation, int page = 1, string? credential = null)
    {
        var token = credential ?? Token;
        if (string.IsNullOrWhiteSpace(token))
            return (Samples.Where(f => f.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList(), 1);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.themoviedb.org/3/search/movie?language=tr-TR&page=" + page + "&query=" + Uri.EscapeDataString(query));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await Client.SendAsync(request, cancellation);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation));
        var films = new List<Film>();
        foreach (var item in json.RootElement.GetProperty("results").EnumerateArray())
        {
            string Field(string name) => item.TryGetProperty(name, out var value) ? value.GetString() ?? "" : "";
            var date = Field("release_date");
            string original = Field("original_title");
            string title = Field("title");
            int id = item.GetProperty("id").GetInt32();
            if (item.TryGetProperty("backdrop_path", out var bProp) && bProp.ValueKind == JsonValueKind.String)
                _backdropPathCache[id] = bProp.GetString();

            films.Add(new Film(id,
                string.IsNullOrWhiteSpace(title) ? original : title,
                date.Length >= 4 ? date[..4] : "", Field("poster_path"), Field("overview"))
            {
                OriginalTitle = original
            });
        }

        return (films, Math.Min(500, json.RootElement.GetProperty("total_pages").GetInt32()));
    }

    internal static async Task<List<TmdbGenre>> GetGenresAsync()
    {
        if (_cachedGenres is { Count: > 0 })
            return _cachedGenres;

        var token = Token;
        if (string.IsNullOrWhiteSpace(token))
            return [];

        try
        {
            string url = "https://api.themoviedb.org/3/genre/movie/list?language=tr-TR";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await Client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            using var stream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);

            var genres = new List<TmdbGenre>();
            if (doc.RootElement.TryGetProperty("genres", out var arr))
            {
                foreach (var g in arr.EnumerateArray())
                {
                    if (g.TryGetProperty("id", out var idProp) && idProp.TryGetInt32(out int id) &&
                        g.TryGetProperty("name", out var nameProp) && nameProp.ValueKind == JsonValueKind.String)
                    {
                        string name = nameProp.GetString() ?? "";
                        if (!string.IsNullOrWhiteSpace(name))
                            genres.Add(new TmdbGenre(id, name));
                    }
                }
            }

            if (genres.Count > 0)
                _cachedGenres = genres;

            return genres;
        }
        catch
        {
            return _cachedGenres ?? [];
        }
    }

    internal static async Task<List<Film>> FetchMoviesAsync(string url)
    {
        var token = Token;
        if (string.IsNullOrWhiteSpace(token))
            return [];

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await Client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);

        var list = new List<Film>();
        if (doc.RootElement.TryGetProperty("results", out var results))
        {
            foreach (var item in results.EnumerateArray())
            {
                if (!item.TryGetProperty("id", out var idProp) || !idProp.TryGetInt32(out int id))
                    continue;

                string title = item.TryGetProperty("title", out var tProp) && tProp.ValueKind == JsonValueKind.String
                    ? tProp.GetString() ?? ""
                    : "";
                if (string.IsNullOrWhiteSpace(title))
                    continue;

                string poster = item.TryGetProperty("poster_path", out var pProp) && pProp.ValueKind == JsonValueKind.String
                    ? pProp.GetString() ?? ""
                    : "";

                if (item.TryGetProperty("backdrop_path", out var bProp) && bProp.ValueKind == JsonValueKind.String)
                    _backdropPathCache[id] = bProp.GetString();

                string overview = item.TryGetProperty("overview", out var oProp) && oProp.ValueKind == JsonValueKind.String
                    ? oProp.GetString() ?? ""
                    : "";

                string year = "";
                if (item.TryGetProperty("release_date", out var dProp) && dProp.ValueKind == JsonValueKind.String)
                {
                    string? rawDate = dProp.GetString();
                    if (!string.IsNullOrWhiteSpace(rawDate) && rawDate.Length >= 4)
                        year = rawDate[..4];
                }

                list.Add(new Film(id, title, year, poster, overview));
            }
        }
        return list;
    }

    internal static string? BuildImageUrl(string? rawPath, string size = "w1280")
    {
        if (string.IsNullOrWhiteSpace(rawPath))
            return null;

        string trimmed = rawPath.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            string url = uri.ToString();
            return url.Replace("/w92/", $"/{size}/")
                      .Replace("/w154/", $"/{size}/")
                      .Replace("/w185/", $"/{size}/")
                      .Replace("/w300/", $"/{size}/")
                      .Replace("/w342/", $"/{size}/")
                      .Replace("/w500/", $"/{size}/")
                      .Replace("/w780/", $"/{size}/");
        }

        string normalized = trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
        return $"https://image.tmdb.org/t/p/{size}{normalized}";
    }

    internal static async Task<Image?> DownloadBitmapAsync(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return null;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, imageUrl);
            using var response = await Client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            byte[] bytes = await response.Content.ReadAsByteArrayAsync();
            if (bytes.Length == 0)
                return null;

            using var ms = new MemoryStream(bytes);
            using var loaded = Image.FromStream(ms);
            return new Bitmap(loaded);
        }
        catch
        {
            return null;
        }
    }

    internal static async Task<(Image? PosterHd, Image? SecondArt)> FetchHdFilmArtAsync(Film film)
    {
        const string posterSize = "w1280";
        string? posterUrl = BuildImageUrl(film.Poster, posterSize);
        Task<Image?> posterTask = DownloadBitmapAsync(posterUrl);

        string? backdropPath = null;
        if (_backdropPathCache.TryGetValue(film.Id, out var cachedBackdrop))
        {
            backdropPath = cachedBackdrop;
        }
        else if (film.Id > 0 && !string.IsNullOrWhiteSpace(Token))
        {
            try
            {
                string detailUrl = $"https://api.themoviedb.org/3/movie/{film.Id}?language=tr-TR";
                using var req = new HttpRequestMessage(HttpMethod.Get, detailUrl);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);

                using var resp = await Client.SendAsync(req);
                if (resp.IsSuccessStatusCode)
                {
                    using var stream = await resp.Content.ReadAsStreamAsync();
                    using var doc = await JsonDocument.ParseAsync(stream);
                    if (doc.RootElement.TryGetProperty("backdrop_path", out var bpProp) && bpProp.ValueKind == JsonValueKind.String)
                        backdropPath = bpProp.GetString();

                    if (string.IsNullOrWhiteSpace(posterUrl) &&
                        doc.RootElement.TryGetProperty("poster_path", out var ppProp) && ppProp.ValueKind == JsonValueKind.String)
                    {
                        posterUrl = BuildImageUrl(ppProp.GetString(), posterSize);
                        posterTask = DownloadBitmapAsync(posterUrl);
                    }
                }
            }
            catch
            {
                // Keep the current poster if the network request fails.
            }
            _backdropPathCache[film.Id] = backdropPath;
        }

        Image? posterHd = await posterTask;
        posterHd ??= await DownloadBitmapAsync(BuildImageUrl(film.Poster, "original"));

        Image? secondArt = null;
        if (!string.IsNullOrWhiteSpace(backdropPath))
        {
            secondArt = await DownloadBitmapAsync(BuildImageUrl(backdropPath, "w1280"))
                     ?? await DownloadBitmapAsync(BuildImageUrl(backdropPath, "original"));
        }

        if (secondArt is null && posterHd is not null)
            secondArt = new Bitmap(posterHd);

        return (posterHd, secondArt);
    }
}