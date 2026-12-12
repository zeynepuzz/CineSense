using CineSense.Business.Algorithms;
using CineSense.Business.Services;
using CineSense.Common;
using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.Data.Seed;

namespace CineSense.Business.Seed;

// Veritabanı boşsa örnek verileri yükler (SRS 2.6: geliştirme ve sunum için seed veri).
//   - 18 tür, 46 film/dizi, yönetmen ve oyuncular
//   - yönetici hesabı + 54 örnek kullanıcı (kişisel hesap uygulamadan kayıt olunarak açılır)
//   - Öneri sisteminin öğrenebilmesi için tutarlı zevklere sahip örnek puanlar
//   - Örnek yorumlar, takip ilişkileri ve aktiviteler
public class DataSeeder
{
    private readonly CineSenseContext _db;
    private readonly IUserService _userService;
    private readonly IClassifierService _classifier;

    public DataSeeder(CineSenseContext db, IUserService userService, IClassifierService classifier)
    {
        _db = db;
        _userService = userService;
        _classifier = classifier;
    }

    public void Seed()
    {
        if (_db.Titles.Any()) return;   // Veri zaten varsa tekrar yükleme
        var random = new Random(42);     // Sabit tohum: her seferinde aynı örnek veri

        // ---- Türler ----
        var genres = SeedData.Genres.Select(g => new Genre { TmdbId = g.TmdbId, Name = g.Name }).ToList();
        _db.Genres.AddRange(genres);
        _db.SaveChanges();
        var genreByTmdb = genres.ToDictionary(g => g.TmdbId);

        // ---- Film / diziler ve kişiler ----
        var people = new Dictionary<string, Person>();
        Person GetPerson(string name)
        {
            if (!people.TryGetValue(name, out var p))
            {
                p = new Person { Name = name };
                people[name] = p;
                _db.People.Add(p);
            }
            return p;
        }

        var titles = new List<Title>();
        int index = 0;
        foreach (var s in SeedData.Titles)
        {
            var title = new Title
            {
                TmdbId = s.TmdbId,
                Name = s.Name,
                Type = s.Type,
                Overview = s.Overview,
                ReleaseDate = new DateTime(s.Year, 1, 1),
                RuntimeMin = s.Type == TitleType.Film ? s.Length : null,
                SeasonCount = s.Type == TitleType.Dizi ? s.Length : null,
                Popularity = 100 - index
            };
            foreach (var g in s.Genres)
                title.TitleGenres.Add(new TitleGenre { Genre = genreByTmdb[g] });
            title.TitlePeople.Add(new TitlePerson { Person = GetPerson(s.Director), Role = PersonRole.Yonetmen });
            for (int i = 0; i < s.Cast.Length; i++)
                title.TitlePeople.Add(new TitlePerson { Person = GetPerson(s.Cast[i]), Role = PersonRole.Oyuncu, Order = i });
            titles.Add(title);
            index++;
        }
        _db.Titles.AddRange(titles);
        _db.SaveChanges();

        // ---- Kullanıcılar ----
        var admin = new User
        {
            UserName = "admin", Email = "admin@example.com", NormalizedEmail = "admin@example.com", DisplayName = "Yönetici",
            PasswordHash = _userService.HashPassword("Yonetici.2026"), Role = UserRole.Admin
        };
        var users = new List<User> { admin };
        for (int i = 0; i < SeedData.FakeUserNames.Length; i++)
        {
            string name = SeedData.FakeUserNames[i];
            users.Add(new User
            {
                UserName = name, Email = name + "@example.com", NormalizedEmail = name + "@example.com",
                DisplayName = SeedData.FakeFullNames[i],
                ShowFullName = i % 4 == 0,                                              // Bazıları adını tam gösterir
                AvatarUrl = i % 3 == 0 ? null : $"/img/avatars/avatar{random.Next(1, 9)}.svg",   // Bazılarının resmi yok
                PasswordHash = _userService.HashPassword("Ornek.Sifre1")
            });
        }
        _db.Users.AddRange(users);
        _db.SaveChanges();

        // Her kullanıcıya iki sistem listesi (FG-19)
        var watchedLists = new Dictionary<int, UserList>();
        foreach (var u in users)
        {
            var watched = new UserList { UserId = u.Id, Name = "İzlediklerim", ListType = ListType.Izlediklerim };
            watchedLists[u.Id] = watched;
            _db.UserLists.Add(watched);
            _db.UserLists.Add(new UserList { UserId = u.Id, Name = "İzleyeceklerim", ListType = ListType.Izleyeceklerim });
        }
        _db.SaveChanges();

        // ---- Puanlar ----
        // Her örnek kullanıcının 2 favori türü var; favori türdeki içeriklere daha yüksek puan verir.
        // Böylece veride "zevk grupları" oluşur ve öneri modeli bunları öğrenebilir.
        var mainGenres = genres.Where(g => new[] { 28, 18, 878, 35, 80, 16, 14, 53 }.Contains(g.TmdbId)).Select(g => g.Id).ToList();
        var quality = titles.ToDictionary(t => t.Id, _ => 6.5 + random.NextDouble() * 2);   // her içeriğin genel kalitesi

        void AddRating(User u, Title t, int score, DateTime date)
        {
            var rating = new Rating { UserId = u.Id, TitleId = t.Id, Score = Math.Clamp(score, 1, 10), CreatedDate = date };
            _db.Ratings.Add(rating);
            _db.Activities.Add(new Activity { UserId = u.Id, Type = ActivityType.Puanladi, TitleId = t.Id, Text = rating.Score.ToString(), CreatedDate = date });
            // Puan verilen içerik "İzlediklerim" listesine de eklenir (uygulamadaki kuralla aynı)
            _db.UserListItems.Add(new UserListItem { ListId = watchedLists[u.Id].Id, TitleId = t.Id, CreatedDate = date });
        }

        foreach (var u in users.Skip(1))   // Yönetici hariç herkes
        {
            var fav = mainGenres.OrderBy(_ => random.Next()).Take(2).ToHashSet();
            var picks = titles.OrderBy(_ => random.Next()).Take(random.Next(15, 26)).ToList();
            foreach (var t in picks)
            {
                bool likesGenre = t.TitleGenres.Any(tg => fav.Contains(tg.GenreId));
                double score = quality[t.Id] + (likesGenre ? 1.8 : -1.5) + (random.NextDouble() - 0.5) * 2;
                AddRating(u, t, (int)Math.Round(score), DateTime.Now.AddDays(-random.Next(0, 360)));
            }
        }

        _db.SaveChanges();

        // ---- Örnek yorumlar (sınıflandırıcıdan geçirilerek) ----
        var sampleTexts = TrainingData.SpoilerTrain.Select(x => x.Text).ToList();
        var fakeUsers = users.Skip(1).ToList();
        for (int i = 0; i < 60; i++)
        {
            var u = fakeUsers[random.Next(fakeUsers.Count)];
            var t = titles[random.Next(titles.Count)];
            var text = sampleTexts[random.Next(sampleTexts.Count)];
            double spoiler = _classifier.GetSpoilerProbability(text);
            var date = DateTime.Now.AddDays(-random.Next(0, 200));
            var review = new Review
            {
                UserId = u.Id, TitleId = t.Id, Content = text, SpoilerScore = spoiler,
                IsSpoiler = spoiler >= Constants.SpoilerThreshold, Sentiment = _classifier.GetSentiment(text),
                LikeCount = random.Next(0, 15), CreatedDate = date
            };
            _db.Reviews.Add(review);
            _db.SaveChanges();
            _db.Activities.Add(new Activity { UserId = u.Id, Type = ActivityType.Yorumladi, TitleId = t.Id, TargetId = review.Id, CreatedDate = date });
        }

        // ---- Takip ilişkileri: her örnek kullanıcı 3 farklı kişiyi takip eder ----
        foreach (var u in fakeUsers)
        {
            foreach (var other in fakeUsers.Where(x => x.Id != u.Id).OrderBy(_ => random.Next()).Take(3))
                _db.Follows.Add(new Follow { FollowerId = u.Id, FollowingId = other.Id });
        }

        // ---- Örnek özel liste ----
        var nolan = new UserList { UserId = fakeUsers[0].Id, Name = "Nolan Filmleri", Description = "Christopher Nolan'ın en iyileri", ListType = ListType.Ozel };
        _db.UserLists.Add(nolan);
        _db.SaveChanges();
        int order = 1;
        foreach (var tmdb in new[] { 155, 27205, 157336, 1124, 872585 })
            _db.UserListItems.Add(new UserListItem { ListId = nolan.Id, TitleId = titles.First(x => x.TmdbId == tmdb).Id, Order = order++ });
        _db.SaveChanges();
    }
}
