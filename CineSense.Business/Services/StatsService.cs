using System.Globalization;
using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.DataAccess.Interfaces;

namespace CineSense.Business.Services;

// Kişisel istatistikler - FG-29
public interface IStatsService
{
    StatsDto GetStats(int userId);
}

public class StatsService : IStatsService
{
    private readonly IRatingRepository _ratings;
    private readonly IReviewRepository _reviews;
    private readonly IUserListItemRepository _listItems;
    private readonly ITitleGenreRepository _titleGenres;

    public StatsService(IRatingRepository ratings, IReviewRepository reviews,
        IUserListItemRepository listItems, ITitleGenreRepository titleGenres)
    {
        _ratings = ratings;
        _reviews = reviews;
        _listItems = listItems;
        _titleGenres = titleGenres;
    }

    public StatsDto GetStats(int userId)
    {
        // "İzlenen" = İzlediklerim listesindeki içerikler. Eklenme tarihi izleme tarihi sayılır.
        // (Puan verilen içerikler otomatik olarak bu listeye eklenir.)
        var all = _listItems.Query()
            .Where(i => i.List.UserId == userId && i.List.ListType == ListType.Izlediklerim)
            .Select(i => new { i.TitleId, Date = i.CreatedDate })
            .ToList();
        var titleIds = all.Select(x => x.TitleId).ToList();

        // En çok izlenen türler
        var topGenres = _titleGenres.Query()
            .Where(tg => titleIds.Contains(tg.TitleId))
            .Select(tg => tg.Genre.Name)
            .ToList()
            .GroupBy(name => name)
            .Select(g => new NameCountDto { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToList();

        // Son 12 ayın aylık izleme sayısı
        var culture = new CultureInfo("tr-TR");
        var monthly = new List<NameCountDto>();
        var start = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddMonths(-11);
        for (int i = 0; i < 12; i++)
        {
            var month = start.AddMonths(i);
            monthly.Add(new NameCountDto
            {
                Name = month.ToString("MMM yy", culture),
                Count = all.Count(x => x.Date.Year == month.Year && x.Date.Month == month.Month)
            });
        }

        var scores = _ratings.Query().Where(r => r.UserId == userId).Select(r => r.Score).ToList();
        return new StatsDto
        {
            TotalWatched = all.Count,
            RatingCount = scores.Count,
            ReviewCount = _reviews.Query().Count(r => r.UserId == userId),
            AverageScore = scores.Count == 0 ? 0 : Math.Round(scores.Average(), 1),
            TopGenres = topGenres,
            Monthly = monthly
        };
    }
}
