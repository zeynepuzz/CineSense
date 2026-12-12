using CineSense.Data.Entities;

namespace CineSense.DataAccess.Interfaces;

public interface IRatingRepository : IRepository<Rating>
{
    Rating? Get(int userId, int titleId);
}
