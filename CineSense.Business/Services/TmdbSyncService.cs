using CineSense.Common;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using CineSense.DataAccess.Tmdb;
using CineSense.Common.Logging;
using Microsoft.Extensions.Caching.Memory;

namespace CineSense.Business.Services;

// TMDB'den film/dizi verisini çekip veritabanına kaydeder - FG-05, FG-06, FG-07
public interface ITmdbSyncService
{
    bool IsConfigured { get; }
    Task<string> SyncAsync();                       // Popüler içerikleri çek, eksik posterleri tamamla
    Task<int> SearchAndImportAsync(string query);   // Veritabanında olmayan içeriği aradığında çek
}

public class TmdbSyncService : ITmdbSyncService
{
    private readonly ITmdbClient _tmdb;
    private readonly ITitleRepository _titles;
    private readonly IGenreRepository _genres;
    private readonly IPersonRepository _people;
    private readonly ITitleGenreRepository _titleGenres;
    private readonly ITitlePersonRepository _titlePeople;
    private readonly ILogService _log;
    private readonly IMemoryCache _cache;

    public TmdbSyncService(ITmdbClient tmdb, ITitleRepository titles, IGenreRepository genres, IPersonRepository people,
        ITitleGenreRepository titleGenres, ITitlePersonRepository titlePeople, ILogService log, IMemoryCache cache)
    {
        _cache = cache;
        _tmdb = tmdb;
        _titles = titles;
        _genres = genres;
        _people = people;
        _titleGenres = titleGenres;
        _titlePeople = titlePeople;
        _log = log;
    }

    public bool IsConfigured => _tmdb.IsConfigured;

    public async Task<string> SyncAsync()
    {
        if (!_tmdb.IsConfigured) return "TMDB API anahtarı girilmemiş.";
        try
        {
            // 1) Türleri güncelle
            foreach (var type in new[] { TitleType.Film, TitleType.Dizi })
                foreach (var g in await _tmdb.GetGenresAsync(type))
                    GetOrCreateGenre(g.Id, g.Name);

            // 2) Popüler film ve dizileri bir KUYRUĞA (Queue) ekle.
            // Queue: İlk giren ilk çıkar (FIFO). İçerikler TMDB'den geldikleri sırayla işlenir.
            var queue = new Queue<(int TmdbId, TitleType Type, double Popularity)>();
            foreach (var type in new[] { TitleType.Film, TitleType.Dizi })
                foreach (var item in await _tmdb.GetPopularAsync(type))
                    queue.Enqueue((item.Id, type, item.Popularity));

            // Kuyruk boşalana kadar sıradaki içeriği al ve veritabanına kaydet
            int count = 0;
            while (queue.Count > 0)
            {
                var next = queue.Dequeue();
                await ImportAsync(next.TmdbId, next.Type, next.Popularity);
                count++;
            }

            // 3) Posteri olmayan mevcut içeriklerin bilgilerini tamamla
            var missing = _titles.Query().Where(t => t.PosterUrl == null && t.TmdbId > 0).ToList();
            foreach (var t in missing) await ImportAsync(t.TmdbId, t.Type, t.Popularity);

            ClearCache();   // Ana sayfa listeleri yeni posterlerle hemen güncellensin
            string message = $"TMDB senkronizasyonu tamamlandı: {count} popüler içerik, {missing.Count} poster güncellemesi.";
            _log.Info(message);
            return message;
        }
        catch (Exception ex)
        {
            // TMDB erişilemezse sistem mevcut veriyle çalışmaya devam eder (FOG-11)
            _log.Error("TMDB senkronizasyon hatası: " + ex.Message);
            return "TMDB'ye ulaşılamadı: " + ex.Message;
        }
    }

    public async Task<int> SearchAndImportAsync(string query)
    {
        if (!_tmdb.IsConfigured) return 0;
        try
        {
            int count = 0;
            foreach (var item in (await _tmdb.SearchAsync(query)).Take(5))
            {
                var type = item.MediaType == "tv" ? TitleType.Dizi : TitleType.Film;
                await ImportAsync(item.Id, type, item.Popularity);
                count++;
            }
            if (count > 0) ClearCache();
            return count;
        }
        catch (Exception ex)
        {
            _log.Error("TMDB arama hatası: " + ex.Message);
            return 0;
        }
    }

    // Tek bir içeriği detaylarıyla birlikte veritabanına ekler veya günceller
    private async Task ImportAsync(int tmdbId, TitleType type, double popularity)
    {
        var detail = await _tmdb.GetDetailAsync(tmdbId, type);
        if (detail == null) return;

        var title = _titles.GetByTmdbId(tmdbId);
        bool isNew = title == null;
        title ??= new Title { TmdbId = tmdbId, Type = type };

        title.Name = (type == TitleType.Film ? detail.Title : detail.Name) ?? title.Name;
        if (!string.IsNullOrWhiteSpace(detail.Overview)) title.Overview = detail.Overview;
        if (detail.PosterPath != null) title.PosterUrl = TmdbClient.ImageBaseUrl + detail.PosterPath;
        var dateText = type == TitleType.Film ? detail.ReleaseDate : detail.FirstAirDate;
        if (DateTime.TryParse(dateText, out var date)) title.ReleaseDate = date;
        title.RuntimeMin = detail.Runtime ?? title.RuntimeMin;
        title.SeasonCount = detail.NumberOfSeasons ?? title.SeasonCount;
        title.Popularity = popularity;

        if (isNew) _titles.Add(title); else _titles.Update(title);
        _titles.Save();

        if (!isNew) return;   // Var olan içeriğin tür ve oyuncu bağlantıları korunur

        // Türler
        foreach (var g in detail.Genres)
        {
            var genre = GetOrCreateGenre(g.Id, g.Name);
            _titleGenres.Add(new TitleGenre { TitleId = title.Id, GenreId = genre.Id });
        }

        // Yönetmen(ler): film için ekipteki "Director", dizi için yapımcı (created_by)
        var directors = type == TitleType.Film
            ? detail.Credits?.Crew.Where(c => c.Job == "Director").ToList() ?? new List<TmdbPerson>()
            : detail.CreatedBy;
        foreach (var d in directors.Take(2))
            _titlePeople.Add(new TitlePerson { TitleId = title.Id, PersonId = GetOrCreatePerson(d).Id, Role = PersonRole.Yonetmen });

        // İlk 5 oyuncu
        foreach (var c in (detail.Credits?.Cast ?? new List<TmdbPerson>()).OrderBy(c => c.Order).Take(5))
            _titlePeople.Add(new TitlePerson
            {
                TitleId = title.Id, PersonId = GetOrCreatePerson(c).Id, Role = PersonRole.Oyuncu,
                CharacterName = c.Character, Order = c.Order
            });

        _titlePeople.Save();
    }

    private Genre GetOrCreateGenre(int tmdbId, string name)
    {
        var genre = _genres.Query().FirstOrDefault(g => g.TmdbId == tmdbId)
                    ?? _genres.Query().FirstOrDefault(g => g.Name == name);
        if (genre != null) return genre;
        genre = new Genre { TmdbId = tmdbId, Name = name };
        _genres.Add(genre);
        _genres.Save();
        return genre;
    }

    private Person GetOrCreatePerson(TmdbPerson p)
    {
        var person = _people.Query().FirstOrDefault(x => x.TmdbId == p.Id)
                     ?? _people.Query().FirstOrDefault(x => x.Name == p.Name);
        if (person != null)
        {
            if (person.TmdbId == 0) { person.TmdbId = p.Id; _people.Update(person); _people.Save(); }
            return person;
        }
        person = new Person
        {
            TmdbId = p.Id,
            Name = p.Name,
            PhotoUrl = p.ProfilePath != null ? TmdbClient.ImageBaseUrl + p.ProfilePath : null
        };
        _people.Add(person);
        _people.Save();
        return person;
    }

    // Önbellekteki tüm listeleri temizler (FOG-02): Veri değişince eski listeler gösterilmesin
    private void ClearCache()
    {
        if (_cache is MemoryCache memoryCache) memoryCache.Clear();
    }
}
