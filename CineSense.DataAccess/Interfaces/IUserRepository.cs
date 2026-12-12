using CineSense.Data.Entities;

namespace CineSense.DataAccess.Interfaces;

public interface IUserRepository : IRepository<User>
{
    User? GetByUserName(string userName);
    User? GetByEmail(string email);
    User? GetByNormalizedEmail(string normalizedEmail);
}
