using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace CineSense.Business.Services;

// Katalog, detay, arama ve keşfet işlemleri - FG-08 ... FG-11
public interface ITitleService
{
    TitleDetailDto? GetDetail(int id);
    List<TitleCardDto> Search(TitleSearchDto filter);
    List<TitleCardDto> GetTrending(int count);
    List<TitleCardDto> GetTopRated(int count);
    Dictionary<string, List<TitleCardDto>> GetGenreShowcases(int perGenre);
    List<GenreDto> GetGenres();
    List<TitleCardDto> GetForOnboarding(int count);
    List<TitleCardDto> GetByIds(List<int> ids);
}

public class TitleService : ITitleService
{
    private readonly ITitleRepository _titles;
    private readonly IGenreRepository _genres;
    private readonly IRatingRepository _ratings;
    private readonly IReviewRepository _reviews;
    private readonly IMemoryCache _cache;

    public TitleService(ITitleRepository titles, IGenreRepository genres, IRatingRepository ratings,
        IReviewRepository reviews, IMemoryCache cache)
    {
        _titles = titles;
        _genres = genres;
        _ratings = ratings;
        _reviews = reviews;
        _cache = cache;
    }

    // Entity -> DTO dönüşümü (kartlarda kullanılan kısa bilgi)
    public static TitleCardDto ToCard(Title t) => new TitleCardDto
    {
        Id = t.Id,
        Name = t.Name,
        Type = t.Type,
        Year = t.ReleaseDate?.Year,
        PosterUrl = t.PosterUrl,
        WeightedRating = Math.Round(t.WeightedRating, 1),
        RatingCount = t.RatingCount
    };

    // İçerik detayı 10 dakika önbellekte tutulur (FOG-02).
    // Puan veya yorum değişince RatingService / ReviewService bu kaydı önbellekten siler.
    public static string DetailCacheKey(int id) => "title_detail_" + id;

    public TitleDetailDto? GetDetail(int id)
    {
        if (_cache.TryGetValue(DetailCacheKey(id), out TitleDetailDto? cached)) return cached;
        var detail = LoadDetail(id);
        if (detail != null)
            _cache.Set(DetailCacheKey(id), detail, TimeSpan.FromMinutes(Constants.CacheMinutes));
        return detail;
    }

    private TitleDetailDto? LoadDetail(int id)
    {
        var t = _titles.GetDetail(id);
        if (t == null) return null;

        // Duygu analizi özeti: olumlu yorumların yüzdesi (FG-17)
        var sentiments = _reviews.Query()
            .Where(r => r.TitleId == id && r.Sentiment != Sentiment.Bilinmiyor)
            .Select(r => r.Sentiment)
            .ToList();
        int? positivePercent = sentiments.Count == 0
            ? null
            : (int)Math.Round(100.0 * sentiments.Count(s => s == Sentiment.Olumlu) / sentiments.Count);

        return new TitleDetailDto
        {
            Id = t.Id,
            TmdbId = t.TmdbId,
            Name = t.Name,
            Type = t.Type,
            Overview = t.Overview,
            PosterUrl = t.PosterUrl,
            ReleaseDate = t.ReleaseDate,
            RuntimeMin = t.RuntimeMin,
            SeasonCount = t.SeasonCount,
            AvgRating = Math.Round(t.AvgRating, 1),
            RatingCount = t.RatingCount,
            WeightedRating = Math.Round(t.WeightedRating, 1),
            Genres = t.TitleGenres.Select(tg => tg.Genre.Name).ToList(),
            Directors = t.TitlePeople.Where(p => p.Role == PersonRole.Yonetmen).Select(p => p.Person.Name).ToList(),
            Cast = t.TitlePeople.Where(p => p.Role == PersonRole.Oyuncu).OrderBy(p => p.Order)
                .Select(p => new CastDto { PersonId = p.PersonId, Name = p.Person.Name, Character = p.CharacterName })
                .ToList(),
            ReviewCount = _reviews.Query().Count(r => r.TitleId == id),
            PositivePercent = positivePercent
        };
    }

    // Arama, filtreleme ve sıralama (FG-09, FG-10)
    public List<TitleCardDto> Search(TitleSearchDto f)
    {
        var query = _titles.Query();

        if (!string.IsNullOrWhiteSpace(f.Query))
        {
            var q = f.Query.Trim().ToLower();
            query = query.Where(t => t.Name.ToLower().Contains(q));
        }
        if (f.GenreId != null) query = query.Where(t => t.TitleGenres.Any(g => g.GenreId == f.GenreId));
        if (f.Type != null) query = query.Where(t => t.Type == f.Type);
        if (f.YearFrom != null) query = query.Where(t => t.ReleaseDate != null && t.ReleaseDate.Value.Year >= f.YearFrom);
        if (f.YearTo != null) query = query.Where(t => t.ReleaseDate != null && t.ReleaseDate.Value.Year <= f.YearTo);
        if (f.MinRating != null) query = query.Where(t => t.WeightedRating >= f.MinRating);
        if (f.MaxRating != null) query = query.Where(t => t.WeightedRating <= f.MaxRating);

        query = f.Sort switch
        {
            SortOption.Populerlik => query.OrderByDescending(t => t.Popularity),
            SortOption.Tarih => query.OrderByDescending(t => t.ReleaseDate),
            _ => query.OrderByDescending(t => t.WeightedRating)
        };

        return query.Take(100).ToList().Select(ToCard).ToList();
    }

    // "Bu hafta trend": son 7 günde en çok puan alanlar (FG-11). 10 dk önbellekte tutulur (FOG-02)
    public List<TitleCardDto> GetTrending(int count)
    {
        return _cache.GetOrCreate("trending_" + count, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(Constants.CacheMinutes);
            var weekAgo = DateTime.Now.AddDays(-7);
            var trendingIds = _ratings.Query()
                .Where(r => r.CreatedDate >= weekAgo)
                .GroupBy(r => r.TitleId)
                .Select(g => new { TitleId = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(count)
                .Select(x => x.TitleId)
                .ToList();

            var titles = _titles.Query().Where(t => trendingIds.Contains(t.Id)).ToList()
                .OrderBy(t => trendingIds.IndexOf(t.Id)).ToList();

            // Yeterli trend yoksa popülerliğe göre tamamla
            if (titles.Count < count)
            {
                var extra = _titles.Query().Where(t => !trendingIds.Contains(t.Id))
                    .OrderByDescending(t => t.Popularity).Take(count - titles.Count).ToList();
                titles.AddRange(extra);
            }
            return titles.Select(ToCard).ToList();
        })!;
    }

    public List<TitleCardDto> GetTopRated(int count)
    {
        return _cache.GetOrCreate("toprated_" + count, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(Constants.CacheMinutes);
            return _titles.Query().OrderByDescending(t => t.WeightedRating).Take(count).ToList()
                .Select(ToCard).ToList();
        })!;
    }

    // Türlere göre vitrinler (FG-11)
    public Dictionary<string, List<TitleCardDto>> GetGenreShowcases(int perGenre)
    {
        return _cache.GetOrCreate("showcases_" + perGenre, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(Constants.CacheMinutes);
            var result = new Dictionary<string, List<TitleCardDto>>();
            var genres = _genres.Query().OrderBy(g => g.Name).ToList();
            foreach (var g in genres)
            {
                var titles = _titles.Query()
                    .Where(t => t.TitleGenres.Any(tg => tg.GenreId == g.Id))
                    .OrderByDescending(t => t.WeightedRating)
                    .Take(perGenre).ToList();
                if (titles.Count >= 3) result[g.Name] = titles.Select(ToCard).ToList();
            }
            return result;
        })!;
    }

    public List<GenreDto> GetGenres() =>
        _genres.Query().OrderBy(g => g.Name).Select(g => new GenreDto { Id = g.Id, Name = g.Name }).ToList();

    // Başlangıç ekranında puanlanacak popüler içerikler (FG-28)
    public List<TitleCardDto> GetForOnboarding(int count) =>
        _titles.Query().OrderByDescending(t => t.RatingCount).ThenByDescending(t => t.Popularity)
            .Take(count).ToList().Select(ToCard).ToList();

    // Verilen id'lerdeki içerikleri, id listesindeki sırayı koruyarak döndürür
    public List<TitleCardDto> GetByIds(List<int> ids)
    {
        var titles = _titles.Query().Where(t => ids.Contains(t.Id)).ToList();
        var result = new List<TitleCardDto>();
        foreach (var id in ids)
        {
            var title = titles.FirstOrDefault(t => t.Id == id);
            if (title != null) result.Add(ToCard(title));
        }
        return result;
    }
}
