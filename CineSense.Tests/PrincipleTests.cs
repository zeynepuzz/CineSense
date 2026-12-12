using CineSense.Business.Algorithms;
using CineSense.Business.Recommendation;
using CineSense.Business.Services;
using CineSense.Data.Entities;

namespace CineSense.Tests;

// Veri yapıları (Stack, LinkedList) ve çok biçimlilik (polymorphism) testleri
public class PrincipleTests
{
    [Fact]
    public void Stack_RecentlyViewed_LastViewedComesFirst()
    {
        var history = new HistoryService();
        history.AddViewed(1, 10);
        history.AddViewed(1, 20);
        history.AddViewed(1, 30);
        Assert.Equal(new List<int> { 30, 20, 10 }, history.GetViewed(1));   // LIFO
    }

    [Fact]
    public void Stack_ViewingAgain_MovesToTopWithoutDuplicate()
    {
        var history = new HistoryService();
        history.AddViewed(1, 10);
        history.AddViewed(1, 20);
        history.AddViewed(1, 10);
        Assert.Equal(new List<int> { 10, 20 }, history.GetViewed(1));
    }

    [Fact]
    public void LinkedList_RecentSearches_KeepsLastFiveWithoutDuplicates()
    {
        var history = new HistoryService();
        foreach (var q in new[] { "a", "b", "c", "d", "e", "f", "b" }) history.AddSearch(1, q);
        Assert.Equal(new List<string> { "b", "f", "e", "d", "c" }, history.GetSearches(1));
    }

    [Fact]
    public void History_IsSeparatePerUser()
    {
        var history = new HistoryService();
        history.AddViewed(1, 10);
        Assert.Empty(history.GetViewed(2));
    }

    [Fact]
    public void Polymorphism_BothStrategiesReturnScoreBetweenZeroAndOne()
    {
        // Liskov: iki strateji de RecommendationStrategy yerine kullanılabilir
        var model = new MatrixFactorization();
        model.Train(new List<(int, int, double)> { (1, 1, 8), (1, 2, 6), (2, 1, 9), (2, 2, 4) });
        var title = new Title { Id = 1, Name = "Film", WeightedRating = 8 };
        var context = new RecommendationContext
        {
            UserId = 1,
            Model = model,
            Features = new Dictionary<int, HashSet<string>> { [1] = new() { "g:1" }, [2] = new() { "g:1" } },
            TitleNames = new Dictionary<int, string> { [1] = "Film", [2] = "Diğer" },
            LikedTitleIds = new List<int> { 2 },
            FavoriteGenres = new HashSet<string> { "g:1" }
        };

        var strategies = new List<RecommendationStrategy> { new HybridStrategy(), new ColdStartStrategy() };
        foreach (var strategy in strategies)
        {
            var result = strategy.Score(title, context);
            Assert.InRange(result.Score, 0, 1);
            Assert.False(string.IsNullOrEmpty(result.Reason));
        }
    }
}
