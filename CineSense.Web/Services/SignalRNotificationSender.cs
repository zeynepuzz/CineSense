using CineSense.Business.Services;
using CineSense.Common.Dtos;
using CineSense.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace CineSense.Web.Services;

// Business katmanındaki INotificationSender arayüzünün SignalR ile uygulanması.
public class SignalRNotificationSender : INotificationSender
{
    private readonly IHubContext<NotificationHub> _hub;

    public SignalRNotificationSender(IHubContext<NotificationHub> hub) => _hub = hub;

    public Task SendAsync(int userId, NotificationDto notification, int unreadCount) =>
        // Tarayıcıdaki "notify" fonksiyonu çalışır (wwwroot/js/site.js)
        _hub.Clients.User(userId.ToString()).SendAsync("notify", notification.Message, notification.Link, unreadCount);
}
