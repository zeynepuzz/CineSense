using CineSense.Common;

namespace CineSense.Data.Entities;

// Hata ve olay kayıtları (FOG-18)
public class Log : BaseEntity
{
    public LogLevelType Level { get; set; }
    public string Message { get; set; } = "";
    public int? UserId { get; set; }
    public string? Path { get; set; }
}
