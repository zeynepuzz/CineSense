using CineSense.Business.Services;
using CineSense.Common;
using CineSense.Common.Dtos;

namespace CineSense.Tests;

// Kullanıcı, takip, aktivite akışı ve bildirim testleri (FG-01, FG-19, FG-22 ... FG-25)
public class UserAndSocialTests
{
    [Fact]
    public void Register_CreatesTwoSystemLists()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var lists = h.Db.UserLists.Where(l => l.UserId == user).ToList();
        Assert.Equal(2, lists.Count);
        Assert.Contains(lists, l => l.ListType == ListType.Izlediklerim);
        Assert.Contains(lists, l => l.ListType == ListType.Izleyeceklerim);
    }

    [Fact]
    public void Register_DuplicateUserName_Fails()
    {
        var h = new TestHelper();
        h.CreateUser("ali");
        var result = h.Get<IUserService>().Register(
            new RegisterDto { UserName = "ali", Email = "baska@test.com", Password = "Sifre.123" }, out _);
        Assert.False(result.Success);
    }

    [Fact]
    public void Register_ShortPassword_Fails()
    {
        var h = new TestHelper();
        var result = h.Get<IUserService>().Register(
            new RegisterDto { UserName = "ali", Email = "ali@test.com", Password = "123" }, out _);
        Assert.False(result.Success);
    }

    [Fact]
    public void Password_IsStoredHashed()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali", "Sifre.123");
        var entity = h.Db.Users.Find(user)!;
        Assert.NotEqual("Sifre.123", entity.PasswordHash);
        Assert.NotNull(h.Get<IUserService>().Login("ali@test.com", "Sifre.123", out _));
    }

    [Fact]
    public void Login_WrongPassword_Fails()
    {
        var h = new TestHelper();
        h.CreateUser("ali", "Sifre.123");
        Assert.Null(h.Get<IUserService>().Login("ali@test.com", "yanlis", out var error));
        Assert.NotNull(error);
    }

    [Fact]
    public void Login_SuspendedUser_Fails()
    {
        var h = new TestHelper();
        int admin = h.CreateUser("panelci");
        int user = h.CreateUser("ali", "Sifre.123");
        h.Get<IAdminService>().ToggleSuspend(admin, user);
        Assert.Null(h.Get<IUserService>().Login("ali@test.com", "Sifre.123", out _));
    }

    [Fact]
    public void Follow_Self_Fails()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        Assert.False(h.Get<ISocialService>().Follow(user, user).Success);
    }

    [Fact]
    public void Follow_Twice_Fails()
    {
        var h = new TestHelper();
        int a = h.CreateUser("ali");
        int b = h.CreateUser("veli");
        var social = h.Get<ISocialService>();
        Assert.True(social.Follow(a, b).Success);
        Assert.False(social.Follow(a, b).Success);
    }

    [Fact]
    public void Follow_CreatesNotificationForFollowedUser()
    {
        var h = new TestHelper();
        int a = h.CreateUser("ali");
        int b = h.CreateUser("veli");
        h.Get<ISocialService>().Follow(a, b);

        var notifications = h.Get<INotificationService>();
        Assert.Equal(1, notifications.GetUnreadCount(b));
        Assert.Equal(0, notifications.GetUnreadCount(a));
    }

    [Fact]
    public void MarkAllRead_ClearsUnreadCount()
    {
        var h = new TestHelper();
        int a = h.CreateUser("ali");
        int b = h.CreateUser("veli");
        h.Get<ISocialService>().Follow(a, b);
        var notifications = h.Get<INotificationService>();
        notifications.MarkAllRead(b);
        Assert.Equal(0, notifications.GetUnreadCount(b));
    }

    [Fact]
    public void Feed_ContainsOnlyFollowedUsersActivities()
    {
        var h = new TestHelper();
        int me = h.CreateUser("ben");
        int followed = h.CreateUser("takip");
        int stranger = h.CreateUser("yabanci");
        var title = h.CreateTitle("Film A");
        h.Get<ISocialService>().Follow(me, followed);

        var ratings = h.Get<IRatingService>();
        ratings.Rate(followed, title.Id, 8);
        ratings.Rate(stranger, title.Id, 3);

        var feed = h.Get<ISocialService>().GetFeed(me, 20);
        Assert.NotEmpty(feed);
        Assert.All(feed, a => Assert.Equal("takip", a.UserName));
    }

    [Fact]
    public void Admin_CannotBeSuspended()
    {
        var h = new TestHelper();
        int a = h.CreateUser("ali");
        int admin = h.CreateUser("panelci");
        var entity = h.Db.Users.Find(admin)!;
        entity.Role = UserRole.Admin;
        h.Db.SaveChanges();

        Assert.False(h.Get<IAdminService>().ToggleSuspend(a, admin).Success);
    }
}
