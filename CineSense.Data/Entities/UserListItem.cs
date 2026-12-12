namespace CineSense.Data.Entities;

public class UserListItem : BaseEntity
{
    public int ListId { get; set; }
    public UserList List { get; set; } = null!;

    public int TitleId { get; set; }
    public Title Title { get; set; } = null!;

    public int Order { get; set; }
}
