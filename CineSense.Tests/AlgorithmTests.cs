using CineSense.Business.Algorithms;
using CineSense.Business.Services;
using CineSense.Common;

namespace CineSense.Tests;

// Öneri ve sınıflandırma algoritmalarının testleri (FG-15, FG-17, FG-26, FG-27, KK-05, KK-06, KK-07)
public class AlgorithmTests
{
    [Fact]
    public void KK07_SpoilerClassifier_TestAccuracyAtLeast75Percent()
    {
        var classifier = new ClassifierService();
        Assert.True(classifier.GetSpoilerTestAccuracy() >= 0.75);
    }

    [Fact]
    public void Sentiment_DetectsPositiveAndNegative()
    {
        var classifier = new ClassifierService();
        Assert.Equal(Sentiment.Olumlu, classifier.GetSentiment("Harika bir film, çok beğendim"));
        Assert.Equal(Sentiment.Olumsuz, classifier.GetSentiment("Berbat ve çok sıkıcı, hiç beğenmedim"));
    }

    [Fact]
    public void Jaccard_ComputesSharedFeatureRatio()
    {
        var a = new HashSet<string> { "g:1", "g:2", "d:5" };
        var b = new HashSet<string> { "g:1", "d:5", "a:9" };
        // Ortak: g:1, d:5 (2)  Birleşim: g:1, g:2, d:5, a:9 (4)  => 0.5
        Assert.Equal(0.5, Similarity.Jaccard(a, b));
        Assert.Equal(0, Similarity.Jaccard(a, new HashSet<string>()));
    }

    [Fact]
    public void KK06_MatrixFactorization_BeatsAverageBaseline()
    {
        // Sentetik veri: iki zevk grubu. Grup 0 ilk 15 filmi sever, grup 1 son 15 filmi sever.
        var random = new Random(1);
        var data = new List<(int, int, double)>();
        for (int u = 0; u < 40; u++)
            foreach (var i in Enumerable.Range(0, 30).OrderBy(_ => random.Next()).Take(20))
            {
                bool likes = (i < 15) == (u % 2 == 0);
                data.Add((u, i, (likes ? 9 : 3) + random.Next(-1, 2)));
            }

        var shuffled = data.OrderBy(_ => random.Next()).ToList();
        var train = shuffled.Take(640).ToList();
        var test = shuffled.Skip(640).ToList();

        var model = new MatrixFactorization();
        model.Train(train);
        double mean = train.Average(r => r.Item3);

        double modelRmse = MatrixFactorization.Rmse(test.Select(r => (r.Item3, model.Predict(r.Item1, r.Item2))));
        double baselineRmse = MatrixFactorization.Rmse(test.Select(r => (r.Item3, mean)));
        Assert.True(modelRmse < baselineRmse, $"Model {modelRmse:0.00} >= Baseline {baselineRmse:0.00}");
    }

    [Fact]
    public void GetSimilar_TitleWithSharedGenreAndDirector_RanksFirst()
    {
        var h = new TestHelper();
        var scifi = h.CreateGenre("Bilim Kurgu");
        var comedy = h.CreateGenre("Komedi");
        var nolan = h.CreatePerson("Christopher Nolan");
        var target = h.CreateTitle("Başlangıç", genres: new[] { scifi }, director: nolan);
        var similar = h.CreateTitle("Yıldızlararası", genres: new[] { scifi }, director: nolan);
        h.CreateTitle("Komedi Filmi", genres: new[] { comedy });

        var result = h.Get<IRecommendationService>().GetSimilar(target.Id, 5);

        Assert.Equal(similar.Id, result.First().Id);
        Assert.DoesNotContain(result, t => t.Id == target.Id);
    }

    [Fact]
    public void KK05_Recommendations_ExcludeRatedTitles()
    {
        var h = new TestHelper();
        var drama = h.CreateGenre("Dram");
        var titles = Enumerable.Range(1, 12).Select(i => h.CreateTitle("Film " + i, genres: new[] { drama })).ToList();
        int me = h.CreateUser("ben");
        int other = h.CreateUser("diger");
        var ratings = h.Get<IRatingService>();
        foreach (var t in titles.Take(6)) ratings.Rate(me, t.Id, 8);
        foreach (var t in titles) ratings.Rate(other, t.Id, 7);

        var recs = h.Get<IRecommendationService>();
        recs.Train();
        var result = recs.GetRecommendations(me, 20);

        var ratedIds = titles.Take(6).Select(t => t.Id).ToHashSet();
        Assert.NotEmpty(result);
        Assert.DoesNotContain(result, r => ratedIds.Contains(r.Title.Id));
    }

    [Fact]
    public void ColdStart_NewUser_GetsFavoriteGenreRecommendations()
    {
        var h = new TestHelper();
        var drama = h.CreateGenre("Dram");
        var horror = h.CreateGenre("Korku");
        var dramaTitle = h.CreateTitle("Dram Filmi", genres: new[] { drama });
        h.CreateTitle("Korku Filmi", genres: new[] { horror });
        int me = h.CreateUser("yeni");
        h.Get<IUserService>().UpdateProfile(me, new CineSense.Common.Dtos.ProfileEditDto
        {
            DisplayName = "Yeni", FavoriteGenreIds = new List<int> { drama.Id }
        });

        var result = h.Get<IRecommendationService>().GetRecommendations(me, 5);

        Assert.Equal(dramaTitle.Id, result.First().Title.Id);
        Assert.Equal("Favori türlerine uygun", result.First().Reason);
    }
}
