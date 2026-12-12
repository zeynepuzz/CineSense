using System.Security.Claims;
using CineSense.Business.Services;
using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Web.Models;
using CineSense.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CineSense.Common.Security;

namespace CineSense.Web.Controllers;

// Kayıt, giriş, çıkış, ayarlar ve başlangıç ekranı - FG-01, FG-02, FG-03, FG-28
public class AccountController : BaseController
{
    private readonly IUserService _users;
    private readonly ITitleService _titles;
    private readonly IRatingService _ratings;
    private readonly IRecommendationService _recommendations;
    private readonly AvatarStorage _avatars;

    public AccountController(IUserService users, ITitleService titles, IRatingService ratings,
        IRecommendationService recommendations, AvatarStorage avatars)
    {
        _avatars = avatars;
        _users = users;
        _titles = titles;
        _ratings = ratings;
        _recommendations = recommendations;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string login, string password, string? returnUrl = null)
    {
        var user = _users.Login(login, password, out var error);
        if (user == null)
        {
            ViewBag.Error = error;
            ViewBag.Login = login;
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        await SignInAsync(user);
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        // FG-28: 5'ten az puanı olan üye başlangıç ekranına yönlendirilir
        if (user.Role != UserRole.Admin && _users.NeedsOnboarding(user.Id))
            return RedirectToAction(nameof(Onboarding));
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterDto());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var result = _users.Register(dto, out var user);
        if (!result.Success)
        {
            // UI-05: Hata, ilgili alanın altında gösterilir
            ViewBag.Error = result.Error;
            ViewBag.ErrorField = result.Field;
            return View(dto);
        }
        await SignInAsync(user!);
        return RedirectToAction(nameof(Onboarding));
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    // Giriş cookie'sine kullanıcı bilgilerini (claim) yazar
    private async Task SignInAsync(LoggedInUserDto user)
    {
        var principal = AuthHelper.CreatePrincipal(user, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }

    // ---------- Ayarlar (FG-03) ----------
    [Authorize, HttpGet]
    public IActionResult Settings()
    {
        var model = new SettingsViewModel
        {
            Profile = _users.GetProfileEdit(UserId) ?? new ProfileEditDto(),
            Genres = _titles.GetGenres(),
            PresetAvatars = AvatarStorage.Presets
        };
        return View(model);
    }

    [Authorize, HttpPost]
    public IActionResult Settings(ProfileEditDto profile)
    {
        ShowResult(_users.UpdateProfile(UserId, profile), "Profiliniz güncellendi.");
        return RedirectToAction(nameof(Settings));
    }

    // ---------- Profil resmi (FG-03) ----------
    [Authorize, HttpPost]
    public async Task<IActionResult> UploadAvatar(IFormFile? file)
    {
        var (url, error) = await _avatars.SaveAsync(UserId, file);
        if (error != null)
        {
            TempData["Error"] = error;
            TempData["ErrorField"] = "avatar";
        }
        else
        {
            _users.SetAvatar(UserId, url);
            TempData["Success"] = "Profil resminiz güncellendi.";
        }
        return RedirectToAction(nameof(Settings));
    }

    [Authorize, HttpPost]
    public IActionResult SetPresetAvatar(string avatar)
    {
        if (!AvatarStorage.Presets.Contains(avatar)) return BadRequest();   // Sadece listedeki avatarlar
        ShowResult(_users.SetAvatar(UserId, avatar), "Profil resminiz güncellendi.");
        return RedirectToAction(nameof(Settings));
    }

    [Authorize, HttpPost]
    public IActionResult RemoveAvatar()
    {
        ShowResult(_users.SetAvatar(UserId, null), "Profil resminiz kaldırıldı.");
        return RedirectToAction(nameof(Settings));
    }

    // ---------- Hesabı sil (FOG-12 soft delete) ----------
    [Authorize, HttpPost]
    public async Task<IActionResult> DeleteAccount(string deletePassword)
    {
        var result = _users.DeleteAccount(UserId, deletePassword);
        if (!result.Success)
        {
            ShowResult(result);
            return RedirectToAction(nameof(Settings));
        }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Hesabınız silindi.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize, HttpPost]
    public IActionResult ChangePassword(string oldPassword, string newPassword)
    {
        ShowResult(_users.ChangePassword(UserId, oldPassword, newPassword), "Şifreniz değiştirildi.");
        return RedirectToAction(nameof(Settings));
    }

    // ---------- Başlangıç ekranı (FG-28) ----------
    [Authorize, HttpGet]
    public IActionResult Onboarding()
    {
        var edit = _users.GetProfileEdit(UserId);
        var model = new OnboardingViewModel
        {
            Titles = _titles.GetForOnboarding(24),
            Genres = _titles.GetGenres(),
            SelectedGenreIds = edit?.FavoriteGenreIds ?? new List<int>()
        };
        return View(model);
    }

    [Authorize, HttpPost]
    public IActionResult Onboarding(List<int> genreIds, Dictionary<int, int?> ratings)
    {
        // Favori türleri kaydet
        var edit = _users.GetProfileEdit(UserId) ?? new ProfileEditDto();
        edit.FavoriteGenreIds = genreIds ?? new List<int>();
        _users.UpdateProfile(UserId, edit);

        // Seçilen puanları kaydet
        foreach (var pair in ratings ?? new Dictionary<int, int?>())
            if (pair.Value != null) _ratings.Rate(UserId, pair.Key, pair.Value.Value);

        if (_users.NeedsOnboarding(UserId))
        {
            TempData["Error"] = $"Size daha iyi öneriler sunabilmemiz için en az {Constants.OnboardingMinRatings} içerik puanlayın.";
            return RedirectToAction(nameof(Onboarding));
        }
        _recommendations.Train();   // Yeni puanlar modele dahil olsun
        TempData["Success"] = "Harika! Önerileriniz hazır.";
        return RedirectToAction("Index", "Recommendations");
    }
}
