using System.Security.Claims;
using CineSense.Common;
using CineSense.Common.Dtos;
using Microsoft.AspNetCore.Mvc;
using CineSense.Common.Security;

namespace CineSense.Web.Controllers;

// Tüm controller'ların ortak yardımcıları.
// INHERITANCE: HomeController, TitlesController ... hepsi BaseController'dan türer.
public abstract class BaseController : Controller
{
    // Giriş yapmış kullanıcının id'si (giriş yoksa null)
    protected int? CurrentUserId => AuthHelper.GetUserId(User);

    // [Authorize] olan action'larda kullanılır
    protected int UserId => CurrentUserId!.Value;

    protected bool IsAdmin => User.IsInRole(Constants.AdminRole);

    // İşlem sonucunu sayfanın üstünde gösterilecek mesaja çevirir
    protected void ShowResult(Result result, string? successMessage = null)
    {
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            TempData["ErrorField"] = result.Field;   // UI-05: hata ilgili alanın altında gösterilir
        }
        else if (successMessage != null) TempData["Success"] = successMessage;
    }

    // Formun geldiği sayfaya geri döner
    protected IActionResult BackTo(string fallbackUrl)
    {
        // Sadece kendi sitemizdeki bir adrese dönülür (dış sitelere yönlendirme engellenir)
        var referer = Request.Headers.Referer.ToString();
        if (Uri.TryCreate(referer, UriKind.Absolute, out var uri)) return LocalRedirect(uri.PathAndQuery);
        return LocalRedirect(fallbackUrl);
    }
}
