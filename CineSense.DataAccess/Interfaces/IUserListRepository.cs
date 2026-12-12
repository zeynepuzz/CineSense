using CineSense.Common;
using CineSense.Data.Entities;

namespace CineSense.DataAccess.Interfaces;

public interface IUserListRepository : IRepository<UserList>
{
    UserList? GetWithItems(int id);                         // Liste ve içindeki filmler
    UserList? GetSystemList(int userId, ListType type);     // İzlediklerim / İzleyeceklerim
}
