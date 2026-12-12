using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using CineSense.Common.Helpers;

namespace CineSense.Business.Services;

// Takip sistemi ve aktivite akışı - FG-22, FG-23
public interface ISocialService
{
    Result Follow(int followerId, int followingId);
    Result Unfollow(int followerId, int followingId);
    List<ActivityDto> GetFeed(int userId, int count);
}

public class SocialService : ISocialService
{
    private readonly IFollowRepository _follows;
    private readonly IUserRepository _users;
    private readonly IActivityRepository _activities;
    private readonly IActivityService _activity;
    private readonly INotificationService _notifications;

    public SocialService(IFollowRepository follows, IUserRepository users, IActivityRepository activities,
        IActivityService activity, INotificationService notifications)
    {
        _follows = follows;
        _users = users;
        _activities = activities;
        _activity = activity;
        _notifications = notifications;
    }

    public Result Follow(int followerId, int followingId)
    {
        if (followerId == followingId) return Result.Fail("Kendinizi takip edemezsiniz.");   // FG-22
        var target = _users.GetById(followingId);
        if (target == null) return Result.Fail("Kullanıcı bulunamadı.");
        if (_follows.Get(followerId, followingId) != null) return Result.Fail("Bu kullanıcıyı zaten takip ediyorsunuz.");

        _follows.Add(new Follow { FollowerId = followerId, FollowingId = followingId });
        _follows.Save();

        var follower = _users.GetById(followerId);
        _activity.Add(followerId, ActivityType.TakipEtti, null, followingId, target.UserName);
        // Takip edilen kişiye anlık bildirim (FG-24)
        string followerName = follower == null ? "" : NameHelper.Format(follower.DisplayName, follower.ShowFullName);
        _notifications.Notify(followingId, followerId, NotificationType.YeniTakipci,
            $"{followerName} sizi takip etmeye başladı.", $"/u/{follower?.UserName}");
        return Result.Ok();
    }

    public Result Unfollow(int followerId, int followingId)
    {
        var follow = _follows.Get(followerId, followingId);
        if (follow == null) return Result.Fail("Bu kullanıcıyı takip etmiyorsunuz.");
        _follows.Remove(follow);
        _follows.Save();
        return Result.Ok();
    }

    // Takip edilen kişilerin son aktiviteleri, yeniden eskiye (FG-23)
    public List<ActivityDto> GetFeed(int userId, int count)
    {
        var followingIds = _follows.GetFollowingIds(userId);
        if (followingIds.Count == 0) return new List<ActivityDto>();

        var items = _activities.Query()
            .Where(a => followingIds.Contains(a.UserId))
            .OrderByDescending(a => a.CreatedDate)
            .Take(count)
            .Select(a => new
            {
                a.User.UserName, a.User.DisplayName, a.User.ShowFullName, a.User.AvatarUrl, a.Type, a.TitleId,
                TitleName = a.Title != null ? a.Title.Name : null,
                a.Text, a.CreatedDate
            })
            .ToList();

        return items.Select(a => new ActivityDto
        {
            UserName = a.UserName,
            DisplayName = NameHelper.Format(a.DisplayName, a.ShowFullName),
            AvatarUrl = a.AvatarUrl,
            Type = a.Type,
            TitleId = a.TitleId,
            TitleName = a.TitleName,
            CreatedDate = a.CreatedDate,
            Text = a.Type switch
            {
                ActivityType.Puanladi => $"\"{a.TitleName}\" içeriğine {a.Text}/10 puan verdi",
                ActivityType.Yorumladi => $"\"{a.TitleName}\" için yorum yazdı",
                ActivityType.ListeyeEkledi => $"\"{a.TitleName}\" içeriğini \"{a.Text}\" listesine ekledi",
                ActivityType.TakipEtti => $"@{a.Text} kullanıcısını takip etmeye başladı",
                _ => ""
            }
        }).ToList();
    }
}
