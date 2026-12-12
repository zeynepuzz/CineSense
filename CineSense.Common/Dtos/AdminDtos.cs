namespace CineSense.Common.Dtos;

// Yönetici paneli DTO'ları - FG-30

public class ReportDto
{
    public int Id { get; set; }
    public int ReviewId { get; set; }
    public string ReviewContent { get; set; } = "";
    public string ReviewAuthor { get; set; } = "";
    public string TitleName { get; set; } = "";
    public string ReporterName { get; set; } = "";
    public string Reason { get; set; } = "";
    public ReportStatus Status { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class AdminUserDto
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string Email { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsSuspended { get; set; }
    public DateTime CreatedDate { get; set; }
}

// Öneri modelinin başarı ölçümleri - KK-06
public class ModelMetricsDto
{
    public int RatingCount { get; set; }
    public double TrainRmse { get; set; }
    public double TestRmse { get; set; }
    public double BaselineRmse { get; set; }
    public DateTime TrainedAt { get; set; }
}

public class LogDto
{
    public LogLevelType Level { get; set; }
    public string Message { get; set; } = "";
    public int? UserId { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class AdminDashboardDto
{
    public int UserCount { get; set; }
    public int TitleCount { get; set; }
    public int ReviewCount { get; set; }
    public int RatingCount { get; set; }
    public int PendingReportCount { get; set; }
    public ModelMetricsDto? Metrics { get; set; }
    public string? SpoilerAccuracy { get; set; }
    public List<ReportDto> Reports { get; set; } = new();
    public List<AdminUserDto> Users { get; set; } = new();
    public List<LogDto> Logs { get; set; } = new();
}
