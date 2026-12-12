namespace CineSense.Data.Entities;

// Bir üyenin bir içeriğe verdiği puan (1-10)
public class Rating : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int TitleId { get; set; }
    public Title Title { get; set; } = null!;

    public int Score { get; set; }                      // VG-01: 1 ile 10 arası
}
