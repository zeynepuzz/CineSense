using CineSense.Business.Services;
using CineSense.Web.Models;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CineSense.Common.Logging;

namespace CineSense.Web.Controllers;

public class HomeController : BaseController
{
    private readonly ITitleService _titles;
    private readonly ISocialService _social;
    private readonly IRecommendationService _recommendations;
    private readonly IUserService _users;
    private readonly ILogService _log;
    private readonly IHistoryService _history;

    public HomeController(ITitleService titles, ISocialService social, IRecommendationService recommendations,
        IUserService users, ILogService log, IHistoryService history)
    {
        _history = history;
        _titles = titles;
        _social = social;
        _recommendations = recommendations;
        _users = users;
        _log = log;
    }

    // Ziyaretçiye trendler; üyeye aktivite akışı + "Senin için" önerileri
    public IActionResult Index()
    {
        var model = new HomeViewModel
        {
            Trending = _titles.GetTrending(12),
            TopRated = _titles.GetTopRated(12)
        };
        if (CurrentUserId != null)
        {
            ViewBag.NeedsOnboarding = _users.NeedsOnboarding(UserId);
            model.Feed = _social.GetFeed(UserId, 20);
            model.Recommendations = _recommendations.GetRecommendations(UserId, 6);
            model.RecentlyViewed = _titles.GetByIds(_history.GetViewed(UserId));   // Stack: en son bakılan önce
        }
        return View(model);
    }

    // Beklenmeyen hata: kullanıcıya dostça mesaj göster, hatayı logla (FOG-18)
    [IgnoreAntiforgeryToken]
    public IActionResult Error()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (feature != null)
            _log.Error(feature.Error.Message, CurrentUserId, feature.Path);
        return View();
    }

    // 404, 403, 429 gibi durum kodları
    [Route("Home/Status/{code:int}"), IgnoreAntiforgeryToken]
    public IActionResult Status(int code)
    {
        ViewBag.Code = code;
        return View();
    }
}
