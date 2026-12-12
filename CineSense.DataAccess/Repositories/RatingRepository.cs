using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class RatingRepository : Repository<Rating>, IRatingRepository
{
    public RatingRepository(CineSenseContext context) : base(context) { }

    public Rating? Get(int userId, int titleId) =>
        _set.FirstOrDefault(r => r.UserId == userId && r.TitleId == titleId);
}
