using CineSense.Common;

namespace CineSense.Data.Entities;

// Bildirim (FG-24, FG-25)
public class Notification : BaseEntity
{
    public int UserId { get; set; }                     // Bildirimi alan
    public User User { get; set; } = null!;

    public int ActorId { get; set; }                    // Bildirime sebep olan
    public User Actor { get; set; } = null!;

    public NotificationType Type { get; set; }
    public string Message { get; set; } = "";
    public string? Link { get; set; }
    public bool IsRead { get; set; }
}
