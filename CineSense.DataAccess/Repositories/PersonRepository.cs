using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class PersonRepository : Repository<Person>, IPersonRepository
{
    public PersonRepository(CineSenseContext context) : base(context) { }
}
