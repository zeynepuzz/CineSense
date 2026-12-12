using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class NotificationRepository : Repository<Notification>, INotificationRepository
{
    public NotificationRepository(CineSenseContext context) : base(context) { }

    public int GetUnreadCount(int userId) =>
        _set.Count(n => n.UserId == userId && !n.IsRead);
}
