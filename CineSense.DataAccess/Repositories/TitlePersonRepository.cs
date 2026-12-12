using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class TitlePersonRepository : Repository<TitlePerson>, ITitlePersonRepository
{
    public TitlePersonRepository(CineSenseContext context) : base(context) { }
}
