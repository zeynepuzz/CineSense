namespace CineSense.Common.Dtos;

// Servis metotlarının sonucunu taşır: başarılı mı, değilse hata mesajı ne?
public class Result
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string? Field { get; set; }   // Hatanın ait olduğu form alanı (UI-05)

    public static Result Ok() => new Result { Success = true };
    public static Result Fail(string error, string? field = null) =>
        new Result { Success = false, Error = error, Field = field };
}

// Giriş yapmış kullanıcının bilgisi (cookie'ye yazılır)
public class LoggedInUserDto
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public UserRole Role { get; set; }
}

public class RegisterDto
{
    public string UserName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public class UserSummaryDto
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? AvatarUrl { get; set; }
}

public class UserRatingDto
{
    public int TitleId { get; set; }
    public string TitleName { get; set; } = "";
    public int Score { get; set; }
}

// Profil sayfası - FG-04
public class UserProfileDto
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public string? FavoriteGenres { get; set; }
    public int FollowerCount { get; set; }
    public int FollowingCount { get; set; }
    public bool IsFollowing { get; set; }
    public bool IsMe { get; set; }
    public List<UserRatingDto> Ratings { get; set; } = new();
    public List<ReviewDto> Reviews { get; set; } = new();
    public List<ListSummaryDto> Lists { get; set; } = new();
}

// Profil düzenleme - FG-03
public class ProfileEditDto
{
    public string DisplayName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public bool ShowFullName { get; set; }
    public List<int> FavoriteGenreIds { get; set; } = new();
}

// Kişisel istatistikler - FG-29
public class StatsDto
{
    public int TotalWatched { get; set; }
    public int RatingCount { get; set; }
    public int ReviewCount { get; set; }
    public double AverageScore { get; set; }
    public List<NameCountDto> TopGenres { get; set; } = new();
    public List<NameCountDto> Monthly { get; set; } = new();
}

public class NameCountDto
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
}
