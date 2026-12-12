using CineSense.Common;
using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CineSense.DataAccess.Repositories;

public class UserListRepository : Repository<UserList>, IUserListRepository
{
    public UserListRepository(CineSenseContext context) : base(context) { }

    public UserList? GetWithItems(int id) =>
        _set.Include(l => l.User)
            .Include(l => l.Items).ThenInclude(i => i.Title)
            .FirstOrDefault(l => l.Id == id);

    public UserList? GetSystemList(int userId, ListType type) =>
        _set.Include(l => l.Items)
            .FirstOrDefault(l => l.UserId == userId && l.ListType == type);
}
