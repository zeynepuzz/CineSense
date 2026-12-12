using CineSense.Common.Logging;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using CineSense.Business.Seed;
using CineSense.Business.Services;
using CineSense.Data;
using CineSense.DataAccess.Interfaces;
using CineSense.DataAccess.Repositories;
using CineSense.DataAccess.Tmdb;
using CineSense.Web.Hubs;
using CineSense.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1) Veritabanı: bağlantı bilgisi Data katmanındaki CineSenseContext'te ----------
builder.Services.AddDbContext<CineSenseContext>(options =>
    options.UseSqlite(CineSenseContext.ConnectionString));

// SOLID - Dependency Injection: Sınıflar ihtiyaç duydukları nesneleri kendileri oluşturmaz (new yazmaz),
// constructor'larında interface olarak ister. Hangi interface için hangi sınıfın verileceği burada belirlenir.
// Scoped: her istek için bir nesne, Singleton: uygulama boyunca tek nesne.

// ---------- 2) DataAccess katmanı: Repository'ler (interface -> sınıf eşlemesi) ----------
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ITitleRepository, TitleRepository>();
builder.Services.AddScoped<IGenreRepository, GenreRepository>();
builder.Services.AddScoped<ITitleGenreRepository, TitleGenreRepository>();
builder.Services.AddScoped<IPersonRepository, PersonRepository>();
builder.Services.AddScoped<ITitlePersonRepository, TitlePersonRepository>();
builder.Services.AddScoped<IRatingRepository, RatingRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IReviewLikeRepository, ReviewLikeRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IUserListRepository, UserListRepository>();
builder.Services.AddScoped<IUserListItemRepository, UserListItemRepository>();
builder.Services.AddScoped<IListLikeRepository, ListLikeRepository>();
builder.Services.AddScoped<IFollowRepository, FollowRepository>();
builder.Services.AddScoped<IActivityRepository, ActivityRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<ILogStore, LogRepository>();          // Common'daki log servisi buraya yazar
builder.Services.AddHttpClient<ITmdbClient, TmdbClient>();

// ---------- 3) Business katmanı: Servisler ----------
builder.Services.AddScoped<ILogService, LogService>();
builder.Services.AddScoped<IActivityService, ActivityService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IListService, ListService>();
builder.Services.AddScoped<ITitleService, TitleService>();
builder.Services.AddScoped<IRatingService, RatingService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<ISocialService, SocialService>();
builder.Services.AddScoped<IStatsService, StatsService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<ITmdbSyncService, TmdbSyncService>();
builder.Services.AddScoped<DataSeeder>();
builder.Services.AddScoped<AvatarStorage>();
builder.Services.AddSingleton<IEmailDomainChecker, DnsEmailDomainChecker>();   // E-posta alan adı DNS kontrolü                          // Profil resmi yükleme
// Singleton: uygulama boyunca tek örnek (eğitilmiş modeller burada saklanır)
builder.Services.AddSingleton<IClassifierService, ClassifierService>();
builder.Services.AddSingleton<RecommendationModel>();
builder.Services.AddSingleton<IHistoryService, HistoryService>();     // Stack / LinkedList ile geçmiş
builder.Services.AddSingleton<INotificationSender, SignalRNotificationSender>();
builder.Services.AddMemoryCache();                                   // FOG-02 önbellek
builder.Services.AddHostedService<TmdbBackgroundService>();          // FG-06 günlük senkronizasyon

// ---------- 4) Web: MVC, kimlik doğrulama, SignalR, istek sınırı ----------
// MVC (Controller + View) ve REST Web API controller'ları
builder.Services.AddControllersWithViews(options =>
{
    // Tüm POST formlarında CSRF koruması (FOG-06)
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

builder.Services.AddSignalR();                                       // FG-24 gerçek zamanlı bildirim

// Yorum ve puanlama: kullanıcı başına dakikada 20 istek (FOG-08)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("yorum", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonim",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// ---------- 5) Veritabanını oluştur, örnek veriyi yükle, modeli eğit ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CineSenseContext>();
    db.Database.EnsureCreated();                                     // Tablolar yoksa oluşturur
    scope.ServiceProvider.GetRequiredService<DataSeeder>().Seed();
    scope.ServiceProvider.GetRequiredService<IRatingService>().RecalculateAll();
    scope.ServiceProvider.GetRequiredService<IRecommendationService>().Train();
}

// ---------- 6) İstek hattı (middleware) ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseExceptionHandler("/Home/Error");                          // Geliştirmede de hatalar loglansın
}
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");
app.UseHttpsRedirection();                                           // IL-01 HTTPS
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHub<NotificationHub>("/hubs/notifications");
app.MapControllerRoute("profile", "u/{userName}", new { controller = "Users", action = "Profile" });
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();
