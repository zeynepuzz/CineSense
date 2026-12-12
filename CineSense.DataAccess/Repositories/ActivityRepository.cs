using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class ActivityRepository : Repository<Activity>, IActivityRepository
{
    public ActivityRepository(CineSenseContext context) : base(context) { }
}
