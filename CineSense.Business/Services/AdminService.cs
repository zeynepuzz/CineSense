using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.DataAccess.Interfaces;
using CineSense.Common.Logging;

namespace CineSense.Business.Services;

// Yönetici paneli işlemleri - FG-30
public interface IAdminService
{
    AdminDashboardDto GetDashboard();
    Result CloseReport(int adminId, int reportId);
    Result ToggleSuspend(int adminId, int userId);
    Result DeleteUser(int adminId, int userId);
}

public class AdminService : IAdminService
{
    private readonly IUserRepository _users;
    private readonly ITitleRepository _titles;
    private readonly IReviewRepository _reviews;
    private readonly IRatingRepository _ratings;
    private readonly IReportRepository _reports;
    private readonly IRecommendationService _recommendations;
    private readonly IClassifierService _classifier;
    private readonly ILogService _log;
    private readonly ILogRepository _logs;
    private readonly IUserService _userService;

    public AdminService(IUserRepository users, ITitleRepository titles, IReviewRepository reviews,
        IRatingRepository ratings, IReportRepository reports, IRecommendationService recommendations,
        IClassifierService classifier, ILogService log, ILogRepository logs, IUserService userService)
    {
        _logs = logs;
        _userService = userService;
        _users = users;
        _titles = titles;
        _reviews = reviews;
        _ratings = ratings;
        _reports = reports;
        _recommendations = recommendations;
        _classifier = classifier;
        _log = log;
    }

    public AdminDashboardDto GetDashboard()
    {
        var pending = _reports.Query()
            .Where(r => r.Status == ReportStatus.Bekliyor)
            .OrderByDescending(r => r.CreatedDate)
            .Select(r => new ReportDto
            {
                Id = r.Id,
                ReviewId = r.ReviewId,
                ReviewContent = r.Review.Content,
                ReviewAuthor = r.Review.User.UserName,
                TitleName = r.Review.Title.Name,
                ReporterName = r.Reporter.UserName,
                Reason = r.Reason,
                Status = r.Status,
                CreatedDate = r.CreatedDate
            })
            .ToList();

        return new AdminDashboardDto
        {
            UserCount = _users.Query().Count(),
            TitleCount = _titles.Query().Count(),
            ReviewCount = _reviews.Query().Count(),
            RatingCount = _ratings.Query().Count(),
            PendingReportCount = pending.Count,
            Reports = pending,
            Metrics = _recommendations.GetMetrics(),
            SpoilerAccuracy = $"%{_classifier.GetSpoilerTestAccuracy() * 100:0}",
            Users = _users.Query().OrderBy(u => u.UserName).Select(u => new AdminUserDto
            {
                Id = u.Id, UserName = u.UserName, Email = u.Email, Role = u.Role,
                IsSuspended = u.IsSuspended, CreatedDate = u.CreatedDate
            }).ToList(),
            // Son 30 log kaydı (FOG-18)
            Logs = _logs.Query().OrderByDescending(l => l.CreatedDate).Take(30)
                .Select(l => new LogDto { Level = l.Level, Message = l.Message, UserId = l.UserId, CreatedDate = l.CreatedDate })
                .ToList()
        };
    }

    // Kullanıcıyı sil (soft delete, FOG-12)
    public Result DeleteUser(int adminId, int userId)
    {
        if (adminId == userId) return Result.Fail("Kendi hesabınızı buradan silemezsiniz.");
        return _userService.SoftDeleteUser(userId);
    }

    // Raporu "incelendi" olarak kapatır
    public Result CloseReport(int adminId, int reportId)
    {
        var report = _reports.GetById(reportId);
        if (report == null) return Result.Fail("Rapor bulunamadı.");
        report.Status = ReportStatus.Incelendi;
        _reports.Update(report);
        _reports.Save();
        _log.Info($"Rapor kapatıldı (id={reportId})", adminId);
        return Result.Ok();
    }

    // Kullanıcıyı askıya alır veya askıdan çıkarır
    public Result ToggleSuspend(int adminId, int userId)
    {
        var user = _users.GetById(userId);
        if (user == null) return Result.Fail("Kullanıcı bulunamadı.");
        if (user.Role == UserRole.Admin) return Result.Fail("Yönetici hesapları askıya alınamaz.");

        user.IsSuspended = !user.IsSuspended;
        _users.Update(user);
        _users.Save();
        _log.Info($"Kullanıcı {(user.IsSuspended ? "askıya alındı" : "askıdan çıkarıldı")}: {user.UserName}", adminId);
        return Result.Ok();
    }
}
