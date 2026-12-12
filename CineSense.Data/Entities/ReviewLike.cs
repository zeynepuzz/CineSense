namespace CineSense.Data.Entities;

public class ReviewLike : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int ReviewId { get; set; }
    public Review Review { get; set; } = null!;
}
