using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class UserListItemRepository : Repository<UserListItem>, IUserListItemRepository
{
    public UserListItemRepository(CineSenseContext context) : base(context) { }
}
