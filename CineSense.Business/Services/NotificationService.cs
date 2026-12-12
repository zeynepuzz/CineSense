using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.Business.Services;

// Bildirimi anlık olarak tarayıcıya gönderen arayüz.
// Business katmanı SignalR'ı bilmez; Web katmanı bu arayüzü SignalR ile uygular.
// SOLID - Dependency Inversion: Üst seviye NotificationService, alt seviye SignalR'a değil bu soyutlamaya bağlıdır.
// SOLID - Open/Closed: E-posta ile bildirim için yeni bir sınıf yazmak yeterli; NotificationService değişmez.
// SOLID - Liskov: SignalRNotificationSender ve NullNotificationSender birbirinin yerine kullanılabilir.
public interface INotificationSender
{
    Task SendAsync(int userId, NotificationDto notification, int unreadCount);
}

// Testlerde ve SignalR olmadığında kullanılan boş uygulama
public class NullNotificationSender : INotificationSender
{
    public Task SendAsync(int userId, NotificationDto notification, int unreadCount) => Task.CompletedTask;
}

// Bildirimleri veritabanına kaydeder ve anlık gönderir - FG-24, FG-25
public interface INotificationService
{
    void Notify(int userId, int actorId, NotificationType type, string message, string? link = null);
    List<NotificationDto> GetAll(int userId);
    int GetUnreadCount(int userId);
    void MarkAllRead(int userId);
}

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notifications;
    private readonly INotificationSender _sender;

    public NotificationService(INotificationRepository notifications, INotificationSender sender)
    {
        _notifications = notifications;
        _sender = sender;
    }

    public void Notify(int userId, int actorId, NotificationType type, string message, string? link = null)
    {
        if (userId == actorId) return;   // Kişi kendi hareketi için bildirim almaz

        // 1) Veritabanına kaydet: çevrimdışı olsa bile girişte görür (FG-25)
        var notification = new Notification
        {
            UserId = userId, ActorId = actorId, Type = type, Message = message, Link = link
        };
        _notifications.Add(notification);
        _notifications.Save();

        // 2) Çevrimiçiyse SignalR ile sayfa yenilemeden gönder (FG-24)
        var dto = ToDto(notification);
        _ = _sender.SendAsync(userId, dto, GetUnreadCount(userId));
    }

    public List<NotificationDto> GetAll(int userId) =>
        _notifications.Query()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedDate)
            .Take(100)
            .ToList()
            .Select(ToDto)
            .ToList();

    public int GetUnreadCount(int userId) => _notifications.GetUnreadCount(userId);

    public void MarkAllRead(int userId)
    {
        var unread = _notifications.Query().Where(n => n.UserId == userId && !n.IsRead).ToList();
        foreach (var n in unread)
        {
            n.IsRead = true;
            _notifications.Update(n);
        }
        _notifications.Save();
    }

    private static NotificationDto ToDto(Notification n) => new NotificationDto
    {
        Id = n.Id, Message = n.Message, Link = n.Link, IsRead = n.IsRead, CreatedDate = n.CreatedDate
    };
}
