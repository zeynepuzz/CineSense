using CineSense.Data.Entities;

namespace CineSense.DataAccess.Interfaces;

public interface INotificationRepository : IRepository<Notification>
{
    int GetUnreadCount(int userId);
}
