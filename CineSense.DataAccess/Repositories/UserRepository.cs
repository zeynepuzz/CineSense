using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(CineSenseContext context) : base(context) { }

    public User? GetByUserName(string userName) =>
        _set.FirstOrDefault(u => u.UserName.ToLower() == userName.ToLower());

    public User? GetByEmail(string email) =>
        _set.FirstOrDefault(u => u.Email.ToLower() == email.ToLower());

    // Silinmiş (soft delete) hesaplar dahil aranmaz: silinen hesabın e-postası yeniden kullanılabilir
    public User? GetByNormalizedEmail(string normalizedEmail) =>
        _set.FirstOrDefault(u => u.NormalizedEmail == normalizedEmail);
}
