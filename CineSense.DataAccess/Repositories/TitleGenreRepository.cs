using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class TitleGenreRepository : Repository<TitleGenre>, ITitleGenreRepository
{
    public TitleGenreRepository(CineSenseContext context) : base(context) { }
}
