using CineSense.Business.Services;
using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CineSense.Web.Controllers;

// Film/dizi detay, arama, keşfet ve puanlama - FG-07 ... FG-13, FG-27
public class TitlesController : BaseController
{
    private readonly ITitleService _titles;
    private readonly IReviewService _reviews;
    private readonly IRatingService _ratings;
    private readonly IListService _lists;
    private readonly IRecommendationService _recommendations;
    private readonly ITmdbSyncService _tmdb;
    private readonly IHistoryService _history;

    public TitlesController(ITitleService titles, IReviewService reviews, IRatingService ratings,
        IListService lists, IRecommendationService recommendations, ITmdbSyncService tmdb, IHistoryService history)
    {
        _history = history;
        _titles = titles;
        _reviews = reviews;
        _ratings = ratings;
        _lists = lists;
        _recommendations = recommendations;
        _tmdb = tmdb;
    }

    public IActionResult Detail(int id, string sort = "likes")
    {
        var title = _titles.GetDetail(id);
        if (title == null) return NotFound();

        var model = new TitleDetailViewModel
        {
            Title = title,
            Sort = sort,
            Reviews = _reviews.GetForTitle(id, CurrentUserId, sort),
            Similar = _recommendations.GetSimilar(id, 6)
        };
        if (CurrentUserId != null)
        {
            _history.AddViewed(UserId, id);   // Son bakılanlar yığınına (Stack) ekle
            model.MyRating = _ratings.GetUserRating(UserId, id);
            model.InWatched = _lists.IsInSystemList(UserId, id, ListType.Izlediklerim);
            model.InWatchlist = _lists.IsInSystemList(UserId, id, ListType.Izleyeceklerim);
            model.MyLists = _lists.GetUserLists(UserId, true).Where(l => l.ListType == ListType.Ozel).ToList();
        }
        return View(model);
    }

    public async Task<IActionResult> Search(TitleSearchDto filter)
    {
        var model = new SearchViewModel { Filter = filter, Genres = _titles.GetGenres() };
        if (CurrentUserId != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.Query)) _history.AddSearch(UserId, filter.Query);
            model.RecentSearches = _history.GetSearches(UserId);   // LinkedList: son 5 arama
        }
        model.Results = _titles.Search(filter);

        // Veritabanında bulunamadıysa TMDB'den çek ve tekrar ara (FG-07)
        if (model.Results.Count == 0 && !string.IsNullOrWhiteSpace(filter.Query) && _tmdb.IsConfigured)
        {
            if (await _tmdb.SearchAndImportAsync(filter.Query) > 0)
            {
                model.Results = _titles.Search(filter);
                model.ImportedFromTmdb = true;
            }
        }
        return View(model);
    }

    public IActionResult Discover()
    {
        var model = new DiscoverViewModel
        {
            Trending = _titles.GetTrending(12),
            TopRated = _titles.GetTopRated(12),
            Showcases = _titles.GetGenreShowcases(8)
        };
        return View(model);
    }

    [Authorize, HttpPost, EnableRateLimiting("yorum")]
    public IActionResult Rate(int titleId, int score)
    {
        ShowResult(_ratings.Rate(UserId, titleId, score), "Puanınız kaydedildi.");
        return RedirectToAction(nameof(Detail), new { id = titleId });
    }

    [Authorize, HttpPost]
    public IActionResult RemoveRating(int titleId)
    {
        ShowResult(_ratings.RemoveRating(UserId, titleId), "Puanınız kaldırıldı.");
        return RedirectToAction(nameof(Detail), new { id = titleId });
    }

    // İzledim / İzleyeceğim butonları (FG-19)
    [Authorize, HttpPost]
    public IActionResult ToggleList(int titleId, ListType type)
    {
        bool added = _lists.ToggleSystemList(UserId, titleId, type);
        string listName = type == ListType.Izlediklerim ? "İzlediklerim" : "İzleyeceklerim";
        TempData["Success"] = added ? $"\"{listName}\" listesine eklendi." : $"\"{listName}\" listesinden çıkarıldı.";
        return RedirectToAction(nameof(Detail), new { id = titleId });
    }

    [Authorize, HttpPost]
    public IActionResult AddToList(int titleId, int listId)
    {
        ShowResult(_lists.AddItem(UserId, listId, titleId), "Listeye eklendi.");
        return RedirectToAction(nameof(Detail), new { id = titleId });
    }
}
