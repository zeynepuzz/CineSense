using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using CineSense.Common.Security;
using CineSense.Common.Helpers;
using CineSense.Common.Logging;

namespace CineSense.Business.Services;

// Kayıt, giriş ve profil işlemleri - FG-01 ... FG-04
public interface IUserService
{
    Result Register(RegisterDto dto, out LoggedInUserDto? user);
    LoggedInUserDto? Login(string userNameOrEmail, string password, out string? error);
    UserProfileDto? GetProfile(string userName, int? currentUserId);
    ProfileEditDto? GetProfileEdit(int userId);
    Result UpdateProfile(int userId, ProfileEditDto dto);
    Result ChangePassword(int userId, string oldPassword, string newPassword);
    bool NeedsOnboarding(int userId);
    List<UserSummaryDto> GetFollowers(string userName);
    List<UserSummaryDto> GetFollowing(string userName);
    string HashPassword(string password);
    Result SetAvatar(int userId, string? avatarUrl);
    string? GetAvatar(int userId);
    Result DeleteAccount(int userId, string password);
    Result SoftDeleteUser(int userId);
}

public class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IRatingRepository _ratings;
    private readonly IReviewRepository _reviews;
    private readonly IFollowRepository _follows;
    private readonly IListService _lists;
    private readonly ILogService _log;
    private readonly IEmailDomainChecker _emailDomains;

    public UserService(IUserRepository users, IRatingRepository ratings, IReviewRepository reviews,
        IFollowRepository follows, IListService lists, ILogService log, IEmailDomainChecker emailDomains)
    {
        _emailDomains = emailDomains;
        _users = users;
        _ratings = ratings;
        _reviews = reviews;
        _follows = follows;
        _lists = lists;
        _log = log;
    }

    // Şifre hash'leme Common katmanındaki PasswordHelper ile yapılır (FOG-05)
    public string HashPassword(string password) => PasswordHelper.Hash(password);

    public Result Register(RegisterDto dto, out LoggedInUserDto? user)
    {
        user = null;
        dto.UserName = (dto.UserName ?? "").Trim();
        dto.Email = (dto.Email ?? "").Trim().ToLowerInvariant();   // E-posta küçük harfle saklanır
        dto.Password ??= "";

        // 1) Kurallar (kurallar Common/Helpers/AccountRules içinde)
        string? error = AccountRules.ValidateUserName(dto.UserName);
        if (error != null) return Result.Fail(error, "UserName");

        error = AccountRules.ValidateEmail(dto.Email);
        if (error != null) return Result.Fail(error, "Email");

        error = AccountRules.ValidatePassword(dto.Password, dto.UserName, dto.Email);
        if (error != null) return Result.Fail(error, "Password");

        // 2) Benzersizlik: Aynı kullanıcı adı veya e-posta ikinci kez kullanılamaz (FG-01, VG-02).
        //    Büyük/küçük harf farkı önemsizdir: "Zeynep" alınmışsa "zeynep" de alınamaz.
        //    E-postada farklı yazımlar (Ayse@..., ay.se@gmail.com, ayse+1@gmail.com) aynı adres sayılır.
        string normalizedEmail = AccountRules.NormalizeEmail(dto.Email);
        if (_users.GetByUserName(dto.UserName) != null) return Result.Fail("Bu kullanıcı adı zaten alınmış.", "UserName");
        if (_users.GetByEmail(dto.Email) != null || _users.GetByNormalizedEmail(normalizedEmail) != null)
            return Result.Fail("Bu e-posta adresiyle zaten bir hesap açılmış. Her e-posta yalnızca bir kez kullanılabilir.", "Email");

        // 3) Alan adı gerçekten var mı? (DNS sorgusu, en son yapılır çünkü en yavaş adım)
        if (!_emailDomains.DomainExists(dto.Email.Split('@')[1]))
            return Result.Fail("Bu e-posta adresinin alan adı bulunamadı. Adresi kontrol et.", "Email");

        var entity = new User
        {
            UserName = dto.UserName,
            Email = dto.Email,
            NormalizedEmail = normalizedEmail,
            DisplayName = dto.UserName,
            PasswordHash = HashPassword(dto.Password!),
            Role = UserRole.Uye
        };
        _users.Add(entity);
        _users.Save();

        // Her üyeye İzlediklerim ve İzleyeceklerim listeleri açılır (FG-19)
        _lists.CreateSystemLists(entity.Id);
        _log.Info($"Yeni kullanıcı kaydı: {entity.UserName}", entity.Id);

        user = ToLoggedIn(entity);
        return Result.Ok();
    }

    // Giriş: kullanıcı adı VEYA e-posta + şifre (FG-02).
    // E-posta geçerlilik kontrolü sadece kayıt olurken yapılır; girişte sadece hesap aranır.
    public LoggedInUserDto? Login(string userNameOrEmail, string password, out string? error)
    {
        error = null;
        string login = (userNameOrEmail ?? "").Trim();
        // İçinde @ varsa e-posta, yoksa kullanıcı adı olarak aranır (kullanıcı adında @ olamaz)
        var user = login.Contains('@') ? _users.GetByEmail(login) : _users.GetByUserName(login);
        if (user == null || !PasswordHelper.Verify(user.PasswordHash, password ?? ""))
        {
            // Güvenlik: Hangisinin yanlış olduğunu söylemeyiz (hesap var mı yok mu belli olmasın)
            error = "Kullanıcı adı/e-posta veya şifre hatalı.";
            return null;
        }
        if (user.IsSuspended)
        {
            error = "Hesabınız yönetici tarafından askıya alınmıştır.";
            _log.Warning($"Askıdaki kullanıcı giriş denemesi: {user.UserName}", user.Id);
            return null;
        }
        _log.Info($"Giriş yapıldı: {user.UserName}", user.Id);
        return ToLoggedIn(user);
    }

    public UserProfileDto? GetProfile(string userName, int? currentUserId)
    {
        var user = _users.GetByUserName(userName);
        if (user == null) return null;

        bool isMe = currentUserId == user.Id;
        var profile = new UserProfileDto
        {
            Id = user.Id,
            UserName = user.UserName,
            DisplayName = NameHelper.Format(user.DisplayName, user.ShowFullName || isMe),
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            FavoriteGenres = user.FavoriteGenres,
            IsMe = isMe,
            FollowerCount = _follows.Query().Count(f => f.FollowingId == user.Id),
            FollowingCount = _follows.Query().Count(f => f.FollowerId == user.Id),
            IsFollowing = currentUserId != null && _follows.Get(currentUserId.Value, user.Id) != null,
            Ratings = _ratings.Query()
                .Where(r => r.UserId == user.Id)
                .OrderByDescending(r => r.CreatedDate)
                .Select(r => new UserRatingDto { TitleId = r.TitleId, TitleName = r.Title.Name, Score = r.Score })
                .ToList(),
            Reviews = _reviews.Query()
                .Where(r => r.UserId == user.Id)
                .OrderByDescending(r => r.CreatedDate)
                .Select(r => new ReviewDto
                {
                    Id = r.Id, UserId = r.UserId, UserName = user.UserName, AvatarUrl = user.AvatarUrl,
                    TitleId = r.TitleId, TitleName = r.Title.Name, Content = r.Content,
                    IsSpoiler = r.IsSpoiler, Sentiment = r.Sentiment, LikeCount = r.LikeCount,
                    IsMine = isMe, CreatedDate = r.CreatedDate
                })
                .ToList(),
            // Başkasının profilinde sadece herkese açık listeler görünür
            Lists = _lists.GetUserLists(user.Id, includePrivate: isMe)
        };
        foreach (var r in profile.Reviews) r.DisplayName = profile.DisplayName;
        return profile;
    }

    public ProfileEditDto? GetProfileEdit(int userId)
    {
        var user = _users.GetById(userId);
        if (user == null) return null;
        return new ProfileEditDto
        {
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            ShowFullName = user.ShowFullName,
            FavoriteGenreIds = ParseGenreIds(user.FavoriteGenres)
        };
    }

    public Result UpdateProfile(int userId, ProfileEditDto dto)
    {
        var user = _users.GetById(userId);
        if (user == null) return Result.Fail("Kullanıcı bulunamadı.");
        if (string.IsNullOrWhiteSpace(dto.DisplayName)) return Result.Fail("Ad soyad boş olamaz.", "DisplayName");

        user.DisplayName = dto.DisplayName.Trim();
        user.ShowFullName = dto.ShowFullName;
        user.Bio = dto.Bio?.Trim();
        user.FavoriteGenres = string.Join(",", dto.FavoriteGenreIds);
        _users.Update(user);
        _users.Save();
        return Result.Ok();
    }

    public Result ChangePassword(int userId, string oldPassword, string newPassword)
    {
        var user = _users.GetById(userId);
        if (user == null) return Result.Fail("Kullanıcı bulunamadı.");
        if (!PasswordHelper.Verify(user.PasswordHash, oldPassword ?? ""))
            return Result.Fail("Mevcut şifre hatalı.", "oldPassword");
        string? error = AccountRules.ValidatePassword(newPassword ?? "", user.UserName, user.Email);
        if (error != null) return Result.Fail(error, "newPassword");
        // Yeni şifre eskisiyle aynı olamaz
        if (PasswordHelper.Verify(user.PasswordHash, newPassword!))
            return Result.Fail("Yeni şifre mevcut şifrenle aynı olamaz.", "newPassword");

        user.PasswordHash = HashPassword(newPassword!);
        _users.Update(user);
        _users.Save();
        return Result.Ok();
    }

    // 5'ten az puanı olan üye başlangıç ekranına yönlendirilir (FG-28)
    public bool NeedsOnboarding(int userId) =>
        _ratings.Query().Count(r => r.UserId == userId) < Constants.OnboardingMinRatings;

    public List<UserSummaryDto> GetFollowers(string userName)
    {
        var user = _users.GetByUserName(userName);
        if (user == null) return new List<UserSummaryDto>();
        return _follows.Query().Where(f => f.FollowingId == user.Id)
            .Select(f => f.Follower).ToList()
            .Select(u => new UserSummaryDto { Id = u.Id, UserName = u.UserName, DisplayName = NameHelper.Format(u.DisplayName, u.ShowFullName), AvatarUrl = u.AvatarUrl })
            .ToList();
    }

    public List<UserSummaryDto> GetFollowing(string userName)
    {
        var user = _users.GetByUserName(userName);
        if (user == null) return new List<UserSummaryDto>();
        return _follows.Query().Where(f => f.FollowerId == user.Id)
            .Select(f => f.Following).ToList()
            .Select(u => new UserSummaryDto { Id = u.Id, UserName = u.UserName, DisplayName = NameHelper.Format(u.DisplayName, u.ShowFullName), AvatarUrl = u.AvatarUrl })
            .ToList();
    }

    // Profil resmi: hazır avatar yolu veya yüklenen dosyanın yolu (FG-03). null = resmi kaldır
    public Result SetAvatar(int userId, string? avatarUrl)
    {
        var user = _users.GetById(userId);
        if (user == null) return Result.Fail("Kullanıcı bulunamadı.");
        user.AvatarUrl = avatarUrl;
        _users.Update(user);
        _users.Save();
        return Result.Ok();
    }

    public string? GetAvatar(int userId) => _users.GetById(userId)?.AvatarUrl;

    // Kullanıcının kendi hesabını silmesi: şifre onayı istenir
    public Result DeleteAccount(int userId, string password)
    {
        var user = _users.GetById(userId);
        if (user == null) return Result.Fail("Kullanıcı bulunamadı.");
        if (!PasswordHelper.Verify(user.PasswordHash, password ?? ""))
            return Result.Fail("Şifre hatalı.", "deletePassword");
        return SoftDeleteUser(userId);
    }

    // Soft delete (FOG-12): Kullanıcı kaydı silinmez, IsDeleted = true yapılır.
    //   - Puanları kalır: içeriklerin ortalama puanları ve istatistikler bozulmaz.
    //   - Yorumları gizlenir (onlar da soft delete), takip ilişkileri kaldırılır.
    //   - Kullanıcı adı ve e-posta anonimleştirilir; aynı e-postayla yeniden kayıt olunabilir.
    public Result SoftDeleteUser(int userId)
    {
        var user = _users.GetById(userId);
        if (user == null) return Result.Fail("Kullanıcı bulunamadı.");
        if (user.Role == UserRole.Admin) return Result.Fail("Yönetici hesapları silinemez.");

        foreach (var review in _reviews.Query().Where(r => r.UserId == userId).ToList())
            _reviews.Delete(review);
        foreach (var follow in _follows.Query().Where(f => f.FollowerId == userId || f.FollowingId == userId).ToList())
            _follows.Remove(follow);

        string oldName = user.UserName;
        user.UserName = $"silinmis_{user.Id}";
        user.Email = $"silinmis_{user.Id}@cinesense.local";
        user.NormalizedEmail = user.Email;   // Eski e-posta serbest kalır
        user.DisplayName = "Silinmiş kullanıcı";
        user.AvatarUrl = null;
        _users.Delete(user);   // IsDeleted = true
        _users.Save();

        _log.Info($"Kullanıcı silindi (soft delete): {oldName}", userId);
        return Result.Ok();
    }

    public static List<int> ParseGenreIds(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? new List<int>()
            : text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

    private static LoggedInUserDto ToLoggedIn(User u) => new LoggedInUserDto
    {
        Id = u.Id, UserName = u.UserName, DisplayName = u.DisplayName, Role = u.Role
    };
}
