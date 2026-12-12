using CineSense.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Bildirimler sayfası - FG-25
[Authorize]
public class NotificationsController : BaseController
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications) => _notifications = notifications;

    public IActionResult Index()
    {
        var list = _notifications.GetAll(UserId);   // Okunmamışlar vurgulu görünsün diye önce listeyi al
        _notifications.MarkAllRead(UserId);         // Sayfa açılınca hepsi okundu sayılır
        return View(list);
    }
}
