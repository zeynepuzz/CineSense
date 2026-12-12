using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CineSense.Web.Hubs;

// SignalR hub'ı: Tarayıcı bu adrese (/hubs/notifications) sürekli açık bir bağlantı kurar.
// Sunucu, Clients.User(id) ile sadece ilgili kullanıcıya mesaj gönderir (FG-24).
// Kullanıcı kimliği giriş cookie'sindeki NameIdentifier değerinden otomatik alınır.
[Authorize]
public class NotificationHub : Hub
{
}
