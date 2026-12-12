using CineSense.Business.Services;
using CineSense.Common;
using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using CineSense.DataAccess.Repositories;
using CineSense.DataAccess.Tmdb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CineSense.Common.Logging;

namespace CineSense.Tests;

// Her test için bellekte (InMemory) yeni ve boş bir veritabanı ile tüm servisleri hazırlar.
// Program.cs'teki kayıtların aynısı, sadece veritabanı farklı.
public class TestHelper
{
    public IServiceProvider Services { get; }
    public CineSenseContext Db => Services.GetRequiredService<CineSenseContext>();
    public T Get<T>() where T : notnull => Services.GetRequiredService<T>();

    public TestHelper()
    {
        var s = new ServiceCollection();
        s.AddDbContext<CineSenseContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        s.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());

        s.AddScoped<IUserRepository, UserRepository>();
        s.AddScoped<ITitleRepository, TitleRepository>();
        s.AddScoped<IGenreRepository, GenreRepository>();
        s.AddScoped<ITitleGenreRepository, TitleGenreRepository>();
        s.AddScoped<IPersonRepository, PersonRepository>();
        s.AddScoped<ITitlePersonRepository, TitlePersonRepository>();
        s.AddScoped<IRatingRepository, RatingRepository>();
        s.AddScoped<IReviewRepository, ReviewRepository>();
        s.AddScoped<IReviewLikeRepository, ReviewLikeRepository>();
        s.AddScoped<IReportRepository, ReportRepository>();
        s.AddScoped<IUserListRepository, UserListRepository>();
        s.AddScoped<IUserListItemRepository, UserListItemRepository>();
        s.AddScoped<IListLikeRepository, ListLikeRepository>();
        s.AddScoped<IFollowRepository, FollowRepository>();
        s.AddScoped<IActivityRepository, ActivityRepository>();
        s.AddScoped<INotificationRepository, NotificationRepository>();
        s.AddScoped<ILogRepository, LogRepository>();
        s.AddScoped<ILogStore, LogRepository>();

        s.AddScoped<ILogService, LogService>();
        s.AddScoped<IActivityService, ActivityService>();
        s.AddScoped<INotificationService, NotificationService>();
        s.AddScoped<IUserService, UserService>();
        s.AddSingleton<IEmailDomainChecker, FakeEmailDomainChecker>();   // Testler internete çıkmaz
        s.AddScoped<IListService, ListService>();
        s.AddScoped<ITitleService, TitleService>();
        s.AddScoped<IRatingService, RatingService>();
        s.AddScoped<IReviewService, ReviewService>();
        s.AddScoped<ISocialService, SocialService>();
        s.AddScoped<IStatsService, StatsService>();
        s.AddScoped<IRecommendationService, RecommendationService>();
        s.AddScoped<IAdminService, AdminService>();
        s.AddSingleton<IClassifierService, ClassifierService>();
        s.AddSingleton<RecommendationModel>();
        s.AddSingleton<INotificationSender, NullNotificationSender>();
        s.AddMemoryCache();
        s.AddScoped<CineSense.Business.Seed.DataSeeder>();

        // Tek scope: testler boyunca aynı DbContext kullanılır
        Services = s.BuildServiceProvider().CreateScope().ServiceProvider;
    }

    // ---- Örnek veri oluşturma yardımcıları ----

    public int CreateUser(string userName, string password = "Sifre.123")
    {
        var result = Get<IUserService>().Register(
            new CineSense.Common.Dtos.RegisterDto { UserName = userName, Email = userName + "@test.com", Password = password },
            out var user);
        Assert.True(result.Success, result.Error);
        return user!.Id;
    }

    public Genre CreateGenre(string name)
    {
        var g = new Genre { Name = name, TmdbId = Db.Genres.Count() + 1 };
        Db.Genres.Add(g);
        Db.SaveChanges();
        return g;
    }

    public Person CreatePerson(string name)
    {
        var p = new Person { Name = name };
        Db.People.Add(p);
        Db.SaveChanges();
        return p;
    }

    public Title CreateTitle(string name, TitleType type = TitleType.Film, Genre[]? genres = null,
        Person? director = null, int year = 2010)
    {
        var t = new Title { Name = name, Type = type, TmdbId = Db.Titles.Count() + 1000, ReleaseDate = new DateTime(year, 1, 1) };
        foreach (var g in genres ?? Array.Empty<Genre>()) t.TitleGenres.Add(new TitleGenre { GenreId = g.Id });
        if (director != null) t.TitlePeople.Add(new TitlePerson { PersonId = director.Id, Role = PersonRole.Yonetmen });
        Db.Titles.Add(t);
        Db.SaveChanges();
        return t;
    }
}

// Testlerde DNS'e sormak yerine kullanılan sahte alan adı kontrolü (DIP sayesinde değiştirilebilir).
// "olmayan-alan-adi.com" dışındaki her alan adını var kabul eder.
public class FakeEmailDomainChecker : IEmailDomainChecker
{
    public bool DomainExists(string domain) => domain != "olmayan-alan-adi.com";
}
