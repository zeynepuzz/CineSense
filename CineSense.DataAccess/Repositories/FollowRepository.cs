using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class FollowRepository : Repository<Follow>, IFollowRepository
{
    public FollowRepository(CineSenseContext context) : base(context) { }

    public Follow? Get(int followerId, int followingId) =>
        _set.FirstOrDefault(f => f.FollowerId == followerId && f.FollowingId == followingId);

    public List<int> GetFollowingIds(int userId) =>
        _set.Where(f => f.FollowerId == userId).Select(f => f.FollowingId).ToList();

    public List<int> GetFollowerIds(int userId) =>
        _set.Where(f => f.FollowingId == userId).Select(f => f.FollowerId).ToList();
}
