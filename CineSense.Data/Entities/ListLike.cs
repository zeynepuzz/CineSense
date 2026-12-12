namespace CineSense.Data.Entities;

// Bir listenin beğenilmesi (FG-21)
public class ListLike : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int ListId { get; set; }
    public UserList List { get; set; } = null!;
}
