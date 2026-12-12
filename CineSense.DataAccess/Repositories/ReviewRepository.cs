using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CineSense.DataAccess.Repositories;

public class ReviewRepository : Repository<Review>, IReviewRepository
{
    public ReviewRepository(CineSenseContext context) : base(context) { }

    public List<Review> GetByTitle(int titleId) =>
        _set.Include(r => r.User)
            .Include(r => r.Likes)
            .Where(r => r.TitleId == titleId)
            .ToList();
}
