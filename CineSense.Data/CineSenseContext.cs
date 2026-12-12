using CineSense.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Data;

// DbContext: Veritabanı ile C# kodu arasındaki köprü.
// Her DbSet bir tabloyu temsil eder.
public class CineSenseContext : DbContext
{
    // Veritabanı bağlantı bilgisi (Data katmanında tutulur).
    // SQL Server'a geçmek için: "Server=...;Database=CineSense;Trusted_Connection=True;" ve UseSqlServer
    public const string ConnectionString = "Data Source=cinesense.db";

    public CineSenseContext(DbContextOptions<CineSenseContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Dışarıdan ayar verilmediyse (örn. testlerde verilir) SQLite kullan
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlite(ConnectionString);
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Title> Titles => Set<Title>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<TitleGenre> TitleGenres => Set<TitleGenre>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<TitlePerson> TitlePeople => Set<TitlePerson>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewLike> ReviewLikes => Set<ReviewLike>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<UserList> UserLists => Set<UserList>();
    public DbSet<UserListItem> UserListItems => Set<UserListItem>();
    public DbSet<ListLike> ListLikes => Set<ListLike>();
    public DbSet<Follow> Follows => Set<Follow>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Log> Logs => Set<Log>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---- Benzersiz alanlar (VG-02) ----
        modelBuilder.Entity<User>().HasIndex(u => u.UserName).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.NormalizedEmail).IsUnique();   // Her e-posta bir kez
        modelBuilder.Entity<Title>().HasIndex(t => t.TmdbId).IsUnique();

        // Bir üye bir içeriğe tek puan verebilir (FG-12)
        modelBuilder.Entity<Rating>().HasIndex(r => new { r.UserId, r.TitleId }).IsUnique();
        modelBuilder.Entity<ReviewLike>().HasIndex(l => new { l.UserId, l.ReviewId }).IsUnique();
        modelBuilder.Entity<ListLike>().HasIndex(l => new { l.UserId, l.ListId }).IsUnique();
        modelBuilder.Entity<UserListItem>().HasIndex(i => new { i.ListId, i.TitleId }).IsUnique();
        modelBuilder.Entity<Follow>().HasIndex(f => new { f.FollowerId, f.FollowingId }).IsUnique();

        // Arama ve akış sorgularını hızlandıran indeksler
        modelBuilder.Entity<Activity>().HasIndex(a => new { a.UserId, a.CreatedDate });
        modelBuilder.Entity<Notification>().HasIndex(n => new { n.UserId, n.IsRead });
        modelBuilder.Entity<Review>().HasIndex(r => new { r.TitleId, r.CreatedDate });

        // ---- Aynı tabloya iki kez bağlanan ilişkiler ----
        // Follow: iki yabancı anahtar da User tablosuna gider
        modelBuilder.Entity<Follow>()
            .HasOne(f => f.Follower).WithMany(u => u.Following)
            .HasForeignKey(f => f.FollowerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Follow>()
            .HasOne(f => f.Following).WithMany(u => u.Followers)
            .HasForeignKey(f => f.FollowingId).OnDelete(DeleteBehavior.Restrict);

        // Notification: alıcı ve bildirimi yapan kişi
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.User).WithMany()
            .HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.Actor).WithMany()
            .HasForeignKey(n => n.ActorId).OnDelete(DeleteBehavior.Restrict);

        // Report: raporlayan kullanıcı
        modelBuilder.Entity<Report>()
            .HasOne(r => r.Reporter).WithMany()
            .HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.Restrict);

        // ---- Soft delete filtresi (VG-04) ----
        // IsDeleted = true olan kayıtlar sorgularda otomatik gizlenir.
        modelBuilder.Entity<User>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Title>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Genre>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<TitleGenre>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Person>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<TitlePerson>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Rating>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Review>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<ReviewLike>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Report>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<UserList>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<UserListItem>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<ListLike>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Follow>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Activity>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Notification>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Log>().HasQueryFilter(x => !x.IsDeleted);
    }
}
