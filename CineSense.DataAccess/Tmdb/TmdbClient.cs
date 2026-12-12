using System.Net.Http.Json;
using CineSense.Common;
using Microsoft.Extensions.Configuration;

namespace CineSense.DataAccess.Tmdb;

// TMDB API'sine HTTPS üzerinden istek atan sınıf (3.2 Yazılım Arayüzleri)
public interface ITmdbClient
{
    bool IsConfigured { get; }      // API anahtarı girilmiş mi?
    Task<List<TmdbItem>> GetPopularAsync(TitleType type);
    Task<TmdbDetail?> GetDetailAsync(int tmdbId, TitleType type);
    Task<List<TmdbItem>> SearchAsync(string query);
    Task<List<TmdbGenre>> GetGenresAsync(TitleType type);
}

public class TmdbClient : ITmdbClient
{
    private const string BaseUrl = "https://api.themoviedb.org/3/";
    public const string ImageBaseUrl = "https://image.tmdb.org/t/p/w500";

    private readonly HttpClient _http;
    private readonly string? _apiKey;

    public TmdbClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(15);
        // Anahtar kodda değil, User Secrets'ta tutulur (FOG-09)
        _apiKey = config["Tmdb:ApiKey"];
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    // Ortak adres oluşturma: api_key ve Türkçe dil parametresi eklenir
    private string Url(string path, string extra = "") =>
        $"{BaseUrl}{path}?api_key={_apiKey}&language=tr-TR{extra}";

    public async Task<List<TmdbItem>> GetPopularAsync(TitleType type)
    {
        if (!IsConfigured) return new List<TmdbItem>();
        string path = type == TitleType.Film ? "movie/popular" : "tv/popular";
        var result = await _http.GetFromJsonAsync<TmdbListResponse>(Url(path));
        return result?.Results ?? new List<TmdbItem>();
    }

    public async Task<TmdbDetail?> GetDetailAsync(int tmdbId, TitleType type)
    {
        if (!IsConfigured) return null;
        string path = (type == TitleType.Film ? "movie/" : "tv/") + tmdbId;
        // append_to_response=credits: oyuncu ve ekip bilgisini aynı istekte getirir
        return await _http.GetFromJsonAsync<TmdbDetail>(Url(path, "&append_to_response=credits"));
    }

    public async Task<List<TmdbItem>> SearchAsync(string query)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(query)) return new List<TmdbItem>();
        var result = await _http.GetFromJsonAsync<TmdbListResponse>(
            Url("search/multi", "&query=" + Uri.EscapeDataString(query)));
        // Sadece film ve dizileri al (kişi sonuçlarını at)
        return result?.Results.Where(r => r.MediaType == "movie" || r.MediaType == "tv").ToList()
               ?? new List<TmdbItem>();
    }

    public async Task<List<TmdbGenre>> GetGenresAsync(TitleType type)
    {
        if (!IsConfigured) return new List<TmdbGenre>();
        string path = type == TitleType.Film ? "genre/movie/list" : "genre/tv/list";
        var result = await _http.GetFromJsonAsync<TmdbGenreResponse>(Url(path));
        return result?.Genres ?? new List<TmdbGenre>();
    }
}
