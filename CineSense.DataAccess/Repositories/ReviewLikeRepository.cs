using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class ReviewLikeRepository : Repository<ReviewLike>, IReviewLikeRepository
{
    public ReviewLikeRepository(CineSenseContext context) : base(context) { }
}
