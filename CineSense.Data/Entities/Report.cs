using CineSense.Common;

namespace CineSense.Data.Entities;

// Uygunsuz yorum raporu
public class Report : BaseEntity
{
    public int ReviewId { get; set; }
    public Review Review { get; set; } = null!;

    public int ReporterId { get; set; }                 // Raporlayan kullanıcı
    public User Reporter { get; set; } = null!;

    public string Reason { get; set; } = "";
    public ReportStatus Status { get; set; } = ReportStatus.Bekliyor;
}
