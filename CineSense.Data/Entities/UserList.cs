using CineSense.Common;

namespace CineSense.Data.Entities;

// Kullanıcı listesi (İzlediklerim, İzleyeceklerim veya özel liste)
public class UserList : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsPublic { get; set; } = true;
    public ListType ListType { get; set; } = ListType.Ozel;
    public int LikeCount { get; set; }

    public List<UserListItem> Items { get; set; } = new();
    public List<ListLike> Likes { get; set; } = new();
}
