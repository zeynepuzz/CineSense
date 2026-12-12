using CineSense.Business.Services;
using CineSense.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Yönetici paneli - FG-30. Sadece Admin rolü erişebilir (FOG-10, KK-09)
[Authorize(Roles = Constants.AdminRole)]
public class AdminController : BaseController
{
    private readonly IAdminService _admin;
    private readonly IReviewService _reviews;
    private readonly IRecommendationService _recommendations;
    private readonly ITmdbSyncService _tmdb;

    public AdminController(IAdminService admin, IReviewService reviews, IRecommendationService recommendations,
        ITmdbSyncService tmdb)
    {
        _admin = admin;
        _reviews = reviews;
        _recommendations = recommendations;
        _tmdb = tmdb;
    }

    public IActionResult Index()
    {
        ViewBag.TmdbConfigured = _tmdb.IsConfigured;
        return View(_admin.GetDashboard());
    }

    // Raporlanan yorumu sil ve raporu kapat
    [HttpPost]
    public IActionResult DeleteReview(int reviewId, int reportId)
    {
        var result = _reviews.Delete(UserId, reviewId, isAdmin: true);
        if (result.Success) _admin.CloseReport(UserId, reportId);
        ShowResult(result, "Yorum silindi ve rapor kapatıldı.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult CloseReport(int reportId)
    {
        ShowResult(_admin.CloseReport(UserId, reportId), "Rapor kapatıldı.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult ToggleSuspend(int userId)
    {
        ShowResult(_admin.ToggleSuspend(UserId, userId), "Kullanıcı durumu güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult DeleteUser(int userId)
    {
        ShowResult(_admin.DeleteUser(UserId, userId), "Kullanıcı silindi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SyncTmdb()
    {
        TempData["Success"] = await _tmdb.SyncAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult TrainModel()
    {
        var m = _recommendations.Train();
        TempData["Success"] = $"Model yeniden eğitildi. Test RMSE: {m.TestRmse}, basit model RMSE: {m.BaselineRmse}";
        return RedirectToAction(nameof(Index));
    }
}
