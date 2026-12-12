using CineSense.Business.Services;
using CineSense.Common;
using CineSense.Common.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CineSense.Tests;

// Yorum, liste ve arama testleri (FG-09, FG-14 ... FG-21, FOG-12)
public class ReviewAndListTests
{
    [Fact]
    public void Create_SpoilerText_IsMarkedAsSpoiler()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var title = h.CreateTitle("Film A");
        h.Get<IReviewService>().Create(user, title.Id, "Sonunda ana karakter ölüyor ve katil kardeşi çıkıyor", false);
        Assert.True(h.Db.Reviews.Single().IsSpoiler);
    }

    [Fact]
    public void Create_NormalText_IsNotSpoiler()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var title = h.CreateTitle("Film A");
        h.Get<IReviewService>().Create(user, title.Id, "Oyunculuklar harika, müzikleri çok güzel", false);
        Assert.False(h.Db.Reviews.Single().IsSpoiler);
    }

    [Fact]
    public void Create_ManualSpoilerFlag_IsAlwaysSpoiler()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var title = h.CreateTitle("Film A");
        h.Get<IReviewService>().Create(user, title.Id, "Çok güzel bir filmdi", true);
        var review = h.Db.Reviews.Single();
        Assert.True(review.IsSpoiler);
        Assert.True(review.IsSpoilerManual);
    }

    [Fact]
    public void Delete_IsSoftDelete_RecordHiddenButKept()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var title = h.CreateTitle("Film A");
        var reviews = h.Get<IReviewService>();
        reviews.Create(user, title.Id, "Güzel bir film", false);
        int id = h.Db.Reviews.Single().Id;

        reviews.Delete(user, id, isAdmin: false);

        Assert.Empty(h.Db.Reviews);                               // Sorgularda görünmez
        Assert.Single(h.Db.Reviews.IgnoreQueryFilters());          // Ama veritabanında durur
    }

    [Fact]
    public void Delete_OtherUsersReview_Fails()
    {
        var h = new TestHelper();
        int owner = h.CreateUser("ali");
        int other = h.CreateUser("veli");
        var title = h.CreateTitle("Film A");
        var reviews = h.Get<IReviewService>();
        reviews.Create(owner, title.Id, "Güzel bir film", false);
        int id = h.Db.Reviews.Single().Id;

        Assert.False(reviews.Delete(other, id, isAdmin: false).Success);
    }

    [Fact]
    public void ToggleLike_IncrementsThenDecrements()
    {
        var h = new TestHelper();
        int owner = h.CreateUser("ali");
        int liker = h.CreateUser("veli");
        var title = h.CreateTitle("Film A");
        var reviews = h.Get<IReviewService>();
        reviews.Create(owner, title.Id, "Güzel bir film", false);
        int id = h.Db.Reviews.Single().Id;

        reviews.ToggleLike(liker, id);
        Assert.Equal(1, h.Db.Reviews.Single().LikeCount);
        reviews.ToggleLike(liker, id);
        Assert.Equal(0, h.Db.Reviews.Single().LikeCount);
    }

    [Fact]
    public void Report_CreatesPendingReport()
    {
        var h = new TestHelper();
        int owner = h.CreateUser("ali");
        int reporter = h.CreateUser("veli");
        var title = h.CreateTitle("Film A");
        var reviews = h.Get<IReviewService>();
        reviews.Create(owner, title.Id, "Güzel bir film", false);
        int id = h.Db.Reviews.Single().Id;

        Assert.True(reviews.Report(reporter, id, "Spam veya reklam").Success);
        Assert.Equal(1, h.Get<IAdminService>().GetDashboard().PendingReportCount);
    }

    [Fact]
    public void AddItem_SameTitleTwice_Fails()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var title = h.CreateTitle("Film A");
        var lists = h.Get<IListService>();
        lists.Create(user, "Favoriler", null, true, out int listId);

        Assert.True(lists.AddItem(user, listId, title.Id).Success);
        Assert.False(lists.AddItem(user, listId, title.Id).Success);
    }

    [Fact]
    public void SystemList_CannotBeDeleted()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var watched = h.Db.UserLists.First(l => l.UserId == user && l.ListType == ListType.Izlediklerim);
        Assert.False(h.Get<IListService>().Delete(user, watched.Id).Success);
    }

    [Fact]
    public void Copy_PublicList_CopiesAllItems()
    {
        var h = new TestHelper();
        int owner = h.CreateUser("ali");
        int other = h.CreateUser("veli");
        var lists = h.Get<IListService>();
        lists.Create(owner, "Favoriler", null, true, out int listId);
        lists.AddItem(owner, listId, h.CreateTitle("Film A").Id);
        lists.AddItem(owner, listId, h.CreateTitle("Film B").Id);

        Assert.True(lists.Copy(other, listId, out int newId).Success);
        var copy = lists.GetDetail(newId, other)!;
        Assert.Equal(2, copy.Items.Count);
        Assert.True(copy.IsMine);
    }

    [Fact]
    public void PrivateList_IsHiddenFromOthers()
    {
        var h = new TestHelper();
        int owner = h.CreateUser("ali");
        int other = h.CreateUser("veli");
        var lists = h.Get<IListService>();
        lists.Create(owner, "Gizli", null, false, out int listId);

        Assert.Null(lists.GetDetail(listId, other));
        Assert.NotNull(lists.GetDetail(listId, owner));
    }

    [Fact]
    public void Search_FiltersByGenreAndType()
    {
        var h = new TestHelper();
        var drama = h.CreateGenre("Dram");
        var comedy = h.CreateGenre("Komedi");
        h.CreateTitle("Dram Filmi", TitleType.Film, new[] { drama });
        h.CreateTitle("Komedi Filmi", TitleType.Film, new[] { comedy });
        h.CreateTitle("Dram Dizisi", TitleType.Dizi, new[] { drama });

        var results = h.Get<ITitleService>().Search(new TitleSearchDto { GenreId = drama.Id, Type = TitleType.Film });

        Assert.Single(results);
        Assert.Equal("Dram Filmi", results[0].Name);
    }
}
