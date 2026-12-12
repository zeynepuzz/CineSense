using CineSense.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Profil ve takip - FG-04, FG-22
public class UsersController : BaseController
{
    private readonly IUserService _users;
    private readonly ISocialService _social;

    public UsersController(IUserService users, ISocialService social)
    {
        _users = users;
        _social = social;
    }

    // Adres: /u/{kullaniciAdi}
    public IActionResult Profile(string userName)
    {
        var profile = _users.GetProfile(userName, CurrentUserId);
        if (profile == null) return NotFound();
        return View(profile);
    }

    // Takipçiler veya takip edilenler listesi
    public IActionResult Follows(string userName, string type = "followers")
    {
        ViewBag.UserName = userName;
        ViewBag.Type = type;
        var list = type == "following" ? _users.GetFollowing(userName) : _users.GetFollowers(userName);
        return View(list);
    }

    [Authorize, HttpPost]
    public IActionResult Follow(int userId, string userName)
    {
        ShowResult(_social.Follow(UserId, userId), "Takip ediliyor.");
        return Redirect("/u/" + Uri.EscapeDataString(userName));
    }

    [Authorize, HttpPost]
    public IActionResult Unfollow(int userId, string userName)
    {
        ShowResult(_social.Unfollow(UserId, userId), "Takipten çıkıldı.");
        return Redirect("/u/" + Uri.EscapeDataString(userName));
    }
}
