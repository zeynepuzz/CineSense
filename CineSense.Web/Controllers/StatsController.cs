using CineSense.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Kişisel istatistikler - FG-29
[Authorize]
public class StatsController : BaseController
{
    private readonly IStatsService _stats;

    public StatsController(IStatsService stats) => _stats = stats;

    public IActionResult Index() => View(_stats.GetStats(UserId));
}
