using CineSense.Data.Entities;

namespace CineSense.DataAccess.Interfaces;

public interface IReviewRepository : IRepository<Review>
{
    List<Review> GetByTitle(int titleId);   // Yazarı ve beğenileriyle birlikte
}
