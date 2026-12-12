using CineSense.Business.Seed;
using CineSense.Business.Services;
using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Common.Helpers;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Tests;

// Sonradan eklenen özelliklerin ve SRS zayıf noktası düzeltmelerinin testleri
public class ImprovementTests
{
    [Fact]
    public void NameHelper_SoyadiKisaltir()
    {
        Assert.Equal("Zeynep U.", NameHelper.Format("Zeynep Uz", false));
        Assert.Equal("Ayşe Nur Y.", NameHelper.Format("Ayşe Nur Yılmaz", false));
        Assert.Equal("Zeynep Uz", NameHelper.Format("Zeynep Uz", true));
        Assert.Equal("Zeynep", NameHelper.Format("Zeynep", false));
    }

    [Fact]
    public void Istatistik_IzlediklerimListesindenHesaplanir()
    {
        var h = new TestHelper();
        int userId = h.CreateUser("izleyici");
        var dram = h.CreateGenre("Dram");
        var film = h.CreateTitle("Film A", genres: new[] { dram });

        // Hiçbir şey izlenmemişken istatistik boş olmalı
        Assert.Equal(0, h.Get<IStatsService>().GetStats(userId).TotalWatched);

        // Puan verince içerik otomatik olarak İzlediklerim'e eklenir
        h.Get<IRatingService>().Rate(userId, film.Id, 8);
        Assert.True(h.Get<IListService>().IsInSystemList(userId, film.Id, ListType.Izlediklerim));
        Assert.Equal(1, h.Get<IStatsService>().GetStats(userId).TotalWatched);
    }

    [Fact]
    public void YorumEklenince_DetayOnbellegiYenilenir()
    {
        var h = new TestHelper();
        int userId = h.CreateUser("yorumcu");
        var film = h.CreateTitle("Film B");
        var titles = h.Get<ITitleService>();

        Assert.Equal(0, titles.GetDetail(film.Id)!.ReviewCount);   // Önbelleğe alındı
        h.Get<IReviewService>().Create(userId, film.Id, "Çok güzel bir filmdi.", false);
        Assert.Equal(1, titles.GetDetail(film.Id)!.ReviewCount);   // Önbellek temizlendiği için güncel
    }

    [Fact]
    public void HesapSilme_SoftDelete_ve_EpostaTekrarKullanilabilir()
    {
        var h = new TestHelper();
        int userId = h.CreateUser("silinecek", "Sifre.123");
        var users = h.Get<IUserService>();

        Assert.False(users.DeleteAccount(userId, "yanlis").Success);   // Yanlış şifre
        Assert.True(users.DeleteAccount(userId, "Sifre.123").Success);

        // Giriş yapılamaz, kayıt veritabanında durur ama IsDeleted = true
        Assert.Null(users.Login("silinecek@test.com", "Sifre.123", out _));
        Assert.Contains(h.Db.Users.IgnoreQueryFilters().ToList(), u => u.Id == userId && u.IsDeleted);

        // Aynı e-posta ile yeniden kayıt olunabilir
        h.CreateUser("silinecek");
    }

    [Fact]
    public void Profil_AdGizliligi()
    {
        var h = new TestHelper();
        int a = h.CreateUser("ali");
        int b = h.CreateUser("veli");
        var users = h.Get<IUserService>();
        users.UpdateProfile(a, new ProfileEditDto { DisplayName = "Ali Yılmaz", ShowFullName = false });

        Assert.Equal("Ali Y.", users.GetProfile("ali", b)!.DisplayName);      // Başkası kısaltılmış görür
        Assert.Equal("Ali Yılmaz", users.GetProfile("ali", a)!.DisplayName);  // Kendisi tam görür

        users.UpdateProfile(a, new ProfileEditDto { DisplayName = "Ali Yılmaz", ShowFullName = true });
        Assert.Equal("Ali Yılmaz", users.GetProfile("ali", b)!.DisplayName);
    }

    // KK-06: Örnek veri üzerinde öneri modelinin test hatası (RMSE),
    // herkese ortalama puanı veren basit tahminden daha düşük olmalı.
    [Fact]
    public void KK06_ModelOrnekVerideBaselinedanIyi()
    {
        var h = new TestHelper();
        h.Get<DataSeeder>().Seed();
        h.Get<IRatingService>().RecalculateAll();
        var metrics = h.Get<IRecommendationService>().Train();

        Assert.True(metrics.TestRmse < metrics.BaselineRmse,
            $"Model RMSE {metrics.TestRmse} >= Baseline {metrics.BaselineRmse}");
    }
}
