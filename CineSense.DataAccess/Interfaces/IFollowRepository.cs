using CineSense.Data.Entities;

namespace CineSense.DataAccess.Interfaces;

public interface IFollowRepository : IRepository<Follow>
{
    Follow? Get(int followerId, int followingId);
    List<int> GetFollowingIds(int userId);   // Kullanıcının takip ettikleri
    List<int> GetFollowerIds(int userId);    // Kullanıcıyı takip edenler
}
