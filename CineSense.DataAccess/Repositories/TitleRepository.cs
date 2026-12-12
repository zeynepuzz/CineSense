using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CineSense.DataAccess.Repositories;

public class TitleRepository : Repository<Title>, ITitleRepository
{
    public TitleRepository(CineSenseContext context) : base(context) { }

    public Title? GetDetail(int id) =>
        _set.Include(t => t.TitleGenres).ThenInclude(tg => tg.Genre)
            .Include(t => t.TitlePeople).ThenInclude(tp => tp.Person)
            .FirstOrDefault(t => t.Id == id);

    public Title? GetByTmdbId(int tmdbId) => _set.FirstOrDefault(t => t.TmdbId == tmdbId);

    public List<Title> GetAllWithFeatures() =>
        _set.Include(t => t.TitleGenres)
            .Include(t => t.TitlePeople)
            .ToList();
}
