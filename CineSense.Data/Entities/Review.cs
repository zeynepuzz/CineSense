using CineSense.Common;

namespace CineSense.Data.Entities;

// Yorum (inceleme)
public class Review : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int TitleId { get; set; }
    public Title Title { get; set; } = null!;

    public string Content { get; set; } = "";
    public bool IsSpoiler { get; set; }                 // Sonuç: spoiler mı?
    public double SpoilerScore { get; set; }            // Modelin verdiği olasılık (0-1)
    public bool IsSpoilerManual { get; set; }           // Yazar kendisi işaretledi mi?
    public Sentiment Sentiment { get; set; }            // Duygu analizi sonucu
    public int LikeCount { get; set; }

    public List<ReviewLike> Likes { get; set; } = new();
    public List<Report> Reports { get; set; } = new();
}
