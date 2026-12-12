using CineSense.Common;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.Business.Services;

// Kullanıcı hareketlerini (puanladı, yorumladı ...) aktivite akışı için kaydeder - FG-23
public interface IActivityService
{
    void Add(int userId, ActivityType type, int? titleId = null, int? targetId = null, string? text = null);
}

public class ActivityService : IActivityService
{
    private readonly IActivityRepository _activities;

    public ActivityService(IActivityRepository activities) => _activities = activities;

    public void Add(int userId, ActivityType type, int? titleId = null, int? targetId = null, string? text = null)
    {
        _activities.Add(new Activity { UserId = userId, Type = type, TitleId = titleId, TargetId = targetId, Text = text });
        _activities.Save();
    }
}
