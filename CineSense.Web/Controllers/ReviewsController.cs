using CineSense.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CineSense.Web.Controllers;

// Yorum yazma, düzenleme, silme, beğenme ve raporlama - FG-14 ... FG-18
[Authorize]
public class ReviewsController : BaseController
{
    private readonly IReviewService _reviews;

    public ReviewsController(IReviewService reviews) => _reviews = reviews;

    [HttpPost, EnableRateLimiting("yorum")]
    public IActionResult Create(int titleId, string content, bool isSpoiler)
    {
        ShowResult(_reviews.Create(UserId, titleId, content, isSpoiler), "Yorumunuz yayınlandı.");
        return RedirectToAction("Detail", "Titles", new { id = titleId });
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var review = _reviews.Get(id);
        if (review == null || review.UserId != UserId) return NotFound();
        return View(review);
    }

    [HttpPost]
    public IActionResult Edit(int id, string content, bool isSpoiler)
    {
        var review = _reviews.Get(id);
        if (review == null) return NotFound();
        var result = _reviews.Update(UserId, id, content, isSpoiler);
        ShowResult(result, "Yorumunuz güncellendi.");
        if (!result.Success) return RedirectToAction(nameof(Edit), new { id });
        return RedirectToAction("Detail", "Titles", new { id = review.TitleId });
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var review = _reviews.Get(id);
        ShowResult(_reviews.Delete(UserId, id, IsAdmin), "Yorum silindi.");
        return review == null ? RedirectToAction("Index", "Home") : RedirectToAction("Detail", "Titles", new { id = review.TitleId });
    }

    [HttpPost]
    public IActionResult Like(int id)
    {
        ShowResult(_reviews.ToggleLike(UserId, id));
        return BackTo("/");
    }

    [HttpPost]
    public IActionResult Report(int id, string reason)
    {
        ShowResult(_reviews.Report(UserId, id, reason), "Raporunuz yöneticilere iletildi. Teşekkürler!");
        return BackTo("/");
    }
}
