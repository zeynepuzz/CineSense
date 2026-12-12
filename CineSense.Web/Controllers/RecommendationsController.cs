using CineSense.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Kişisel öneriler - FG-26, FG-28
[Authorize]
public class RecommendationsController : BaseController
{
    private readonly IRecommendationService _recommendations;
    private readonly IUserService _users;

    public RecommendationsController(IRecommendationService recommendations, IUserService users)
    {
        _recommendations = recommendations;
        _users = users;
    }

    public IActionResult Index()
    {
        ViewBag.NeedsOnboarding = _users.NeedsOnboarding(UserId);
        return View(_recommendations.GetRecommendations(UserId, 24));
    }
}
