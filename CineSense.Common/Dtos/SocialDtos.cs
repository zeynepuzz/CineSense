namespace CineSense.Common.Dtos;

public class ReviewDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public int TitleId { get; set; }
    public string TitleName { get; set; } = "";
    public string Content { get; set; } = "";
    public bool IsSpoiler { get; set; }
    public Sentiment Sentiment { get; set; }
    public int LikeCount { get; set; }
    public bool LikedByMe { get; set; }
    public bool IsMine { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class ListSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsPublic { get; set; }
    public ListType ListType { get; set; }
    public int ItemCount { get; set; }
    public int LikeCount { get; set; }
    public string OwnerUserName { get; set; } = "";
}

public class ListDetailDto : ListSummaryDto
{
    public int OwnerId { get; set; }
    public bool IsMine { get; set; }
    public List<TitleCardDto> Items { get; set; } = new();
}

// Aktivite akışında bir satır - FG-23
public class ActivityDto
{
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public ActivityType Type { get; set; }
    public int? TitleId { get; set; }
    public string? TitleName { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedDate { get; set; }
}

public class NotificationDto
{
    public int Id { get; set; }
    public string Message { get; set; } = "";
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedDate { get; set; }
}

// Öneri listesindeki bir satır - FG-26
public class RecommendationDto
{
    public TitleCardDto Title { get; set; } = new();
    public double Score { get; set; }
    public string Reason { get; set; } = "";
}
