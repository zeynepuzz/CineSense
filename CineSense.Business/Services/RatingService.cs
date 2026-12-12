using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace CineSense.Business.Services;

// Puanlama ve ağırlıklı puan hesabı - FG-12, FG-13
// SOLID - Single Responsibility: Bu sınıfın tek işi puanlama. Yorum, liste vb. başka servislerde.
public interface IRatingService
{
    Result Rate(int userId, int titleId, int score);
    Result RemoveRating(int userId, int titleId);
    int? GetUserRating(int userId, int titleId);
    void RecalculateAll();
}

public class RatingService : IRatingService
{
    private readonly IRatingRepository _ratings;
    private readonly ITitleRepository _titles;
    private readonly IActivityService _activity;
    private readonly IListService _lists;
    private readonly IMemoryCache _cache;

    public RatingService(IRatingRepository ratings, ITitleRepository titles, IActivityService activity,
        IListService lists, IMemoryCache cache)
    {
        _ratings = ratings;
        _titles = titles;
        _activity = activity;
        _lists = lists;
        _cache = cache;
    }

    public Result Rate(int userId, int titleId, int score)
    {
        if (score < 1 || score > 10) return Result.Fail("Puan 1 ile 10 arasında olmalıdır.");   // VG-01
        var title = _titles.GetById(titleId);
        if (title == null) return Result.Fail("İçerik bulunamadı.");

        // Daha önce puan verdiyse yeni kayıt açılmaz, mevcut puan güncellenir (FG-12, KK-03)
        var existing = _ratings.Get(userId, titleId);
        if (existing != null)
        {
            existing.Score = score;
            _ratings.Update(existing);
        }
        else
        {
            _ratings.Add(new Rating { UserId = userId, TitleId = titleId, Score = score });
        }
        _ratings.Save();

        RecalculateTitle(title);                                                       // VG-03
        _lists.EnsureInWatched(userId, titleId);                                       // İzlediklerim'e ekle
        _activity.Add(userId, ActivityType.Puanladi, titleId, null, score.ToString());
        return Result.Ok();
    }

    public Result RemoveRating(int userId, int titleId)
    {
        var existing = _ratings.Get(userId, titleId);
        if (existing == null) return Result.Fail("Puan bulunamadı.");
        _ratings.Remove(existing);
        _ratings.Save();

        var title = _titles.GetById(titleId);
        if (title != null) RecalculateTitle(title);
        return Result.Ok();
    }

    public int? GetUserRating(int userId, int titleId) => _ratings.Get(userId, titleId)?.Score;

    // Bayesian ağırlıklı ortalama (FG-13):  WR = (v / (v+m)) × R + (m / (v+m)) × C
    // R: içeriğin ortalama puanı, v: oy sayısı, m: minimum oy eşiği, C: site ortalaması
    // Az oy alan içeriğin puanı site ortalamasına doğru çekilir; böylece 1 oyla 10 alan
    // bir film listenin tepesine çıkamaz (KK-02).
    public static double CalculateWeightedRating(double r, int v, double c, int m)
    {
        if (v == 0) return 0;
        return (double)v / (v + m) * r + (double)m / (v + m) * c;
    }

    // Tek bir içeriğin ortalama, oy sayısı ve ağırlıklı puanını yeniden hesaplar
    private void RecalculateTitle(Title title)
    {
        var scores = _ratings.Query().Where(r => r.TitleId == title.Id).Select(r => r.Score).ToList();
        double siteAverage = GetSiteAverage();

        title.RatingCount = scores.Count;
        title.AvgRating = scores.Count == 0 ? 0 : scores.Average();
        title.WeightedRating = CalculateWeightedRating(title.AvgRating, title.RatingCount, siteAverage,
            Constants.MinVotesForWeightedRating);
        _titles.Update(title);
        _titles.Save();
        _cache.Remove(TitleService.DetailCacheKey(title.Id));   // Önbellekteki eski detayı sil
    }

    // Tüm içeriklerin puanlarını yeniden hesaplar (açılışta ve örnek veri yüklenince)
    public void RecalculateAll()
    {
        double siteAverage = GetSiteAverage();
        var stats = _ratings.Query()
            .GroupBy(r => r.TitleId)
            .Select(g => new { TitleId = g.Key, Count = g.Count(), Avg = g.Average(r => r.Score) })
            .ToList();

        foreach (var title in _titles.GetAll())
        {
            var s = stats.FirstOrDefault(x => x.TitleId == title.Id);
            title.RatingCount = s?.Count ?? 0;
            title.AvgRating = s?.Avg ?? 0;
            title.WeightedRating = CalculateWeightedRating(title.AvgRating, title.RatingCount, siteAverage,
                Constants.MinVotesForWeightedRating);
            _titles.Update(title);
        }
        _titles.Save();
    }

    private double GetSiteAverage() =>
        _ratings.Query().Any() ? _ratings.Query().Average(r => r.Score) : 0;
}
