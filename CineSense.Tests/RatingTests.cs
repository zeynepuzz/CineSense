using CineSense.Business.Services;
using CineSense.Common;

namespace CineSense.Tests;

// Puanlama ve ağırlıklı puan testleri (FG-12, FG-13, VG-01, VG-03)
public class RatingTests
{
    [Fact]
    public void KK02_OneVotePerfectScore_RanksBelowManyVotesHighScore()
    {
        double siteAverage = 6.5;
        double oneVote = RatingService.CalculateWeightedRating(10, 1, siteAverage, Constants.MinVotesForWeightedRating);
        double manyVotes = RatingService.CalculateWeightedRating(8.5, 500, siteAverage, Constants.MinVotesForWeightedRating);
        Assert.True(oneVote < manyVotes);
    }

    [Fact]
    public void WeightedRating_ZeroVotes_ReturnsZero()
    {
        Assert.Equal(0, RatingService.CalculateWeightedRating(0, 0, 7, 3));
    }

    [Fact]
    public void WeightedRating_ManyVotes_ApproachesOwnAverage()
    {
        double wr = RatingService.CalculateWeightedRating(9, 100000, 5, 3);
        Assert.InRange(wr, 8.99, 9.0);
    }

    [Fact]
    public void KK03_RatingSameTitleTwice_UpdatesExistingRating()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var title = h.CreateTitle("Film A");
        var service = h.Get<IRatingService>();

        service.Rate(user, title.Id, 5);
        service.Rate(user, title.Id, 9);

        Assert.Single(h.Db.Ratings.Where(r => r.UserId == user && r.TitleId == title.Id));
        Assert.Equal(9, service.GetUserRating(user, title.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Rate_ScoreOutOfRange_Fails(int score)
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var title = h.CreateTitle("Film A");
        var result = h.Get<IRatingService>().Rate(user, title.Id, score);
        Assert.False(result.Success);
    }

    [Fact]
    public void Rate_RecalculatesTitleAverageAndCount()
    {
        var h = new TestHelper();
        int u1 = h.CreateUser("ali");
        int u2 = h.CreateUser("veli");
        var title = h.CreateTitle("Film A");
        var service = h.Get<IRatingService>();

        service.Rate(u1, title.Id, 6);
        service.Rate(u2, title.Id, 10);

        var updated = h.Db.Titles.Find(title.Id)!;
        Assert.Equal(2, updated.RatingCount);
        Assert.Equal(8, updated.AvgRating);
        Assert.True(updated.WeightedRating > 0);
    }

    [Fact]
    public void RemoveRating_RecalculatesTitle()
    {
        var h = new TestHelper();
        int user = h.CreateUser("ali");
        var title = h.CreateTitle("Film A");
        var service = h.Get<IRatingService>();

        service.Rate(user, title.Id, 7);
        service.RemoveRating(user, title.Id);

        Assert.Equal(0, h.Db.Titles.Find(title.Id)!.RatingCount);
        Assert.Null(service.GetUserRating(user, title.Id));
    }
}
