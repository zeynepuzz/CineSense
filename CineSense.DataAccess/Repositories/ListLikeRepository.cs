using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class ListLikeRepository : Repository<ListLike>, IListLikeRepository
{
    public ListLikeRepository(CineSenseContext context) : base(context) { }
}
