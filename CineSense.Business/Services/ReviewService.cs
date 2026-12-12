using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using CineSense.Common.Helpers;
using Microsoft.Extensions.Caching.Memory;
using CineSense.Common.Logging;

namespace CineSense.Business.Services;

// Yorum işlemleri - FG-14 ... FG-18
public interface IReviewService
{
    Result Create(int userId, int titleId, string content, bool markedAsSpoiler);
    Result Update(int userId, int reviewId, string content, bool markedAsSpoiler);
    Result Delete(int userId, int reviewId, bool isAdmin);
    ReviewDto? Get(int reviewId);
    List<ReviewDto> GetForTitle(int titleId, int? currentUserId, string sort);
    Result ToggleLike(int userId, int reviewId);
    Result Report(int userId, int reviewId, string reason);
}

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;
    private readonly IReviewLikeRepository _likes;
    private readonly IReportRepository _reports;
    private readonly ITitleRepository _titles;
    private readonly IFollowRepository _follows;
    private readonly IUserRepository _users;
    private readonly IClassifierService _classifier;
    private readonly IActivityService _activity;
    private readonly INotificationService _notifications;
    private readonly ILogService _log;
    private readonly IMemoryCache _cache;

    public ReviewService(IReviewRepository reviews, IReviewLikeRepository likes, IReportRepository reports,
        ITitleRepository titles, IFollowRepository follows, IUserRepository users, IClassifierService classifier,
        IActivityService activity, INotificationService notifications, ILogService log, IMemoryCache cache)
    {
        _cache = cache;
        _reviews = reviews;
        _likes = likes;
        _reports = reports;
        _titles = titles;
        _follows = follows;
        _users = users;
        _classifier = classifier;
        _activity = activity;
        _notifications = notifications;
        _log = log;
    }

    public Result Create(int userId, int titleId, string content, bool markedAsSpoiler)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Trim().Length < 3)
            return Result.Fail("Yorum en az 3 karakter olmalıdır.", "content");
        if (content.Length > 2000) return Result.Fail("Yorum en fazla 2000 karakter olabilir.", "content");
        var title = _titles.GetById(titleId);
        if (title == null) return Result.Fail("İçerik bulunamadı.");

        var review = new Review { UserId = userId, TitleId = titleId };
        ApplyContent(review, content, markedAsSpoiler);
        _reviews.Add(review);
        _reviews.Save();

        _activity.Add(userId, ActivityType.Yorumladi, titleId, review.Id);
        _cache.Remove(TitleService.DetailCacheKey(titleId));   // Yorum sayısı değişti

        // Takipçilere "yeni yorum" bildirimi (FG-24)
        var author = _users.GetById(userId);
        string authorName = author == null ? "" : NameHelper.Format(author.DisplayName, author.ShowFullName);
        foreach (var followerId in _follows.GetFollowerIds(userId))
        {
            _notifications.Notify(followerId, userId, NotificationType.YeniYorum,
                $"{authorName} \"{title.Name}\" için yorum yazdı.", $"/Titles/Detail/{titleId}");
        }
        return Result.Ok();
    }

    public Result Update(int userId, int reviewId, string content, bool markedAsSpoiler)
    {
        var review = _reviews.GetById(reviewId);
        if (review == null || review.UserId != userId) return Result.Fail("Yorum bulunamadı.");
        if (string.IsNullOrWhiteSpace(content) || content.Trim().Length < 3)
            return Result.Fail("Yorum en az 3 karakter olmalıdır.", "content");

        ApplyContent(review, content, markedAsSpoiler);
        _reviews.Update(review);
        _reviews.Save();
        _cache.Remove(TitleService.DetailCacheKey(review.TitleId));
        return Result.Ok();
    }

    // Metni kaydeder ve spoiler / duygu sınıflandırıcılarını çalıştırır (FG-15, FG-17)
    private void ApplyContent(Review review, string content, bool markedAsSpoiler)
    {
        review.Content = content.Trim();
        review.SpoilerScore = _classifier.GetSpoilerProbability(review.Content);
        review.IsSpoilerManual = markedAsSpoiler;
        // Yazar işaretlediyse ya da model olasılığı eşiğin üstündeyse spoiler kabul edilir
        review.IsSpoiler = markedAsSpoiler || review.SpoilerScore >= Constants.SpoilerThreshold;
        review.Sentiment = _classifier.GetSentiment(review.Content);
    }

    // Soft delete: yorum gizlenir ama raporlar ve istatistikler bozulmaz (FOG-12)
    public Result Delete(int userId, int reviewId, bool isAdmin)
    {
        var review = _reviews.GetById(reviewId);
        if (review == null) return Result.Fail("Yorum bulunamadı.");
        if (review.UserId != userId && !isAdmin) return Result.Fail("Bu yorumu silme yetkiniz yok.");

        _reviews.Delete(review);
        _reviews.Save();
        _cache.Remove(TitleService.DetailCacheKey(review.TitleId));
        _log.Info($"Yorum silindi (id={reviewId}){(isAdmin ? " - yönetici" : "")}", userId);
        return Result.Ok();
    }

    public ReviewDto? Get(int reviewId)
    {
        var r = _reviews.GetById(reviewId);
        if (r == null) return null;
        return new ReviewDto { Id = r.Id, UserId = r.UserId, TitleId = r.TitleId, Content = r.Content, IsSpoiler = r.IsSpoilerManual };
    }

    // sort: "likes" = en çok beğenilen, "new" = en yeni (FG-16)
    public List<ReviewDto> GetForTitle(int titleId, int? currentUserId, string sort)
    {
        var reviews = _reviews.GetByTitle(titleId);
        var ordered = sort == "new"
            ? reviews.OrderByDescending(r => r.CreatedDate)
            : reviews.OrderByDescending(r => r.LikeCount).ThenByDescending(r => r.CreatedDate);

        return ordered.Select(r => new ReviewDto
        {
            Id = r.Id,
            UserId = r.UserId,
            UserName = r.User.UserName,
            DisplayName = NameHelper.Format(r.User.DisplayName, r.User.ShowFullName),
            AvatarUrl = r.User.AvatarUrl,
            TitleId = r.TitleId,
            Content = r.Content,
            IsSpoiler = r.IsSpoiler,
            Sentiment = r.Sentiment,
            LikeCount = r.LikeCount,
            LikedByMe = currentUserId != null && r.Likes.Any(l => l.UserId == currentUserId),
            IsMine = currentUserId == r.UserId,
            CreatedDate = r.CreatedDate
        }).ToList();
    }

    // Yorum beğen / beğeniyi geri al (FG-16)
    public Result ToggleLike(int userId, int reviewId)
    {
        var review = _reviews.GetById(reviewId);
        if (review == null) return Result.Fail("Yorum bulunamadı.");
        if (review.UserId == userId) return Result.Fail("Kendi yorumunuzu beğenemezsiniz.");

        var like = _likes.Query().FirstOrDefault(l => l.UserId == userId && l.ReviewId == reviewId);
        if (like != null)
        {
            _likes.Remove(like);
            review.LikeCount = Math.Max(0, review.LikeCount - 1);
        }
        else
        {
            _likes.Add(new ReviewLike { UserId = userId, ReviewId = reviewId });
            review.LikeCount++;
            var title = _titles.GetById(review.TitleId);
            _notifications.Notify(review.UserId, userId, NotificationType.YorumBegeni,
                $"\"{title?.Name}\" yorumunuz beğenildi.", $"/Titles/Detail/{review.TitleId}");
        }
        _reviews.Update(review);
        _reviews.Save();
        return Result.Ok();
    }

    // Uygunsuz yorumu raporla (FG-18)
    public Result Report(int userId, int reviewId, string reason)
    {
        var review = _reviews.GetById(reviewId);
        if (review == null) return Result.Fail("Yorum bulunamadı.");
        if (string.IsNullOrWhiteSpace(reason)) return Result.Fail("Bir gerekçe seçin.");
        if (_reports.Query().Any(r => r.ReviewId == reviewId && r.ReporterId == userId && r.Status == ReportStatus.Bekliyor))
            return Result.Fail("Bu yorumu zaten raporladınız.");

        _reports.Add(new Report { ReviewId = reviewId, ReporterId = userId, Reason = reason });
        _reports.Save();
        _log.Info($"Yorum raporlandı (id={reviewId}, gerekçe={reason})", userId);
        return Result.Ok();
    }
}
