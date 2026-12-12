using CineSense.Common;

namespace CineSense.Data.Entities;

// Aktivite akışı kaydı (FG-23)
public class Activity : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public ActivityType Type { get; set; }
    public int? TitleId { get; set; }
    public Title? Title { get; set; }
    public int? TargetId { get; set; }                  // Örn: takip edilen kullanıcı veya liste id'si
    public string? Text { get; set; }                   // Ek bilgi: puan değeri, liste adı vb.
}
