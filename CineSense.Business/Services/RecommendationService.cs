using CineSense.Business.Algorithms;
using CineSense.Business.Recommendation;
using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.Business.Services;

// Eğitilmiş modeli uygulama boyunca saklayan sınıf (Singleton).
// Model her istekte değil, önceden eğitilir (FOG-03).
public class RecommendationModel
{
    public MatrixFactorization? Model { get; set; }
    public ModelMetricsDto? Metrics { get; set; }
}

// Kişisel öneri ve "Buna benzerler" - FG-26, FG-27, FG-28
public interface IRecommendationService
{
    ModelMetricsDto Train();
    List<RecommendationDto> GetRecommendations(int userId, int count);
    List<TitleCardDto> GetSimilar(int titleId, int count);
    ModelMetricsDto? GetMetrics();
}

public class RecommendationService : IRecommendationService
{
    private readonly RecommendationModel _holder;
    private readonly IRatingRepository _ratings;
    private readonly ITitleRepository _titles;
    private readonly IUserRepository _users;
    private readonly IUserListItemRepository _listItems;

    public RecommendationService(RecommendationModel holder, IRatingRepository ratings, ITitleRepository titles,
        IUserRepository users, IUserListItemRepository listItems)
    {
        _holder = holder;
        _ratings = ratings;
        _titles = titles;
        _users = users;
        _listItems = listItems;
    }

    public ModelMetricsDto? GetMetrics() => _holder.Metrics;

    // Modeli eğitir ve başarısını ölçer (FG-30, KK-06)
    public ModelMetricsDto Train()
    {
        var data = _ratings.Query()
            .Select(r => new { r.UserId, r.TitleId, r.Score })
            .ToList()
            .Select(r => (r.UserId, r.TitleId, (double)r.Score))
            .ToList();

        var metrics = new ModelMetricsDto { RatingCount = data.Count, TrainedAt = DateTime.Now };
        if (data.Count < 10)
        {
            _holder.Metrics = metrics;
            return metrics;
        }

        // 1) Başarı ölçümü: verinin %80'i ile eğit, modelin görmediği %20 ile test et
        var random = new Random(7);
        var shuffled = data.OrderBy(_ => random.Next()).ToList();
        int trainSize = (int)(shuffled.Count * 0.8);
        var train = shuffled.Take(trainSize).ToList();
        var test = shuffled.Skip(trainSize).ToList();

        var testModel = new MatrixFactorization();
        testModel.Train(train);
        double mean = train.Average(r => r.Item3);

        metrics.TrainRmse = Math.Round(MatrixFactorization.Rmse(train.Select(r => (r.Item3, testModel.Predict(r.UserId, r.TitleId)))), 3);
        metrics.TestRmse = Math.Round(MatrixFactorization.Rmse(test.Select(r => (r.Item3, testModel.Predict(r.UserId, r.TitleId)))), 3);
        // Karşılaştırma: herkese ortalama puanı tahmin eden basit model
        metrics.BaselineRmse = Math.Round(MatrixFactorization.Rmse(test.Select(r => (r.Item3, mean))), 3);

        // 2) Asıl model: tüm veriyle eğitilip saklanır
        var finalModel = new MatrixFactorization();
        finalModel.Train(data);
        _holder.Model = finalModel;
        _holder.Metrics = metrics;
        return metrics;
    }

    // Bir içeriğin özellik kümesi: türleri, yönetmenleri ve ilk 5 oyuncusu
    public static HashSet<string> GetFeatures(Title t)
    {
        var set = new HashSet<string>();
        foreach (var g in t.TitleGenres) set.Add("g:" + g.GenreId);
        foreach (var p in t.TitlePeople.Where(p => p.Role == PersonRole.Yonetmen)) set.Add("d:" + p.PersonId);
        foreach (var p in t.TitlePeople.Where(p => p.Role == PersonRole.Oyuncu).OrderBy(p => p.Order).Take(5))
            set.Add("a:" + p.PersonId);
        return set;
    }

    // "Buna benzerler" (FG-27): Jaccard benzerliği en yüksek içerikler
    public List<TitleCardDto> GetSimilar(int titleId, int count)
    {
        var all = _titles.GetAllWithFeatures();
        var target = all.FirstOrDefault(t => t.Id == titleId);
        if (target == null) return new List<TitleCardDto>();
        var targetFeatures = GetFeatures(target);

        return all.Where(t => t.Id != titleId)
            .Select(t => new { Title = t, Score = Similarity.Jaccard(targetFeatures, GetFeatures(t)) })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Title.WeightedRating)
            .Take(count)
            .Select(x => TitleService.ToCard(x.Title))
            .ToList();
    }

    // Kişisel öneriler (FG-26) ve yeni üye için soğuk başlangıç (FG-28)
    public List<RecommendationDto> GetRecommendations(int userId, int count)
    {
        var user = _users.GetById(userId);
        if (user == null) return new List<RecommendationDto>();

        var allTitles = _titles.GetAllWithFeatures();
        var myRatings = _ratings.Query().Where(r => r.UserId == userId).ToList();

        // Hesap için gerekli bilgileri hazırla
        var context = new RecommendationContext
        {
            UserId = userId,
            Model = _holder.Model,
            Features = allTitles.ToDictionary(t => t.Id, t => GetFeatures(t)),
            TitleNames = allTitles.ToDictionary(t => t.Id, t => t.Name),
            FavoriteGenres = UserService.ParseGenreIds(user.FavoriteGenres).Select(g => "g:" + g).ToHashSet()
        };
        context.LikedTitleIds = myRatings
            .Where(r => r.Score >= 7 && context.Features.ContainsKey(r.TitleId))
            .Select(r => r.TitleId).ToList();

        // Puanlanmış veya listeye eklenmiş içerikler önerilmez (FG-26, KK-05)
        var excluded = myRatings.Select(r => r.TitleId).ToHashSet();
        foreach (var id in _listItems.Query().Where(i => i.List.UserId == userId).Select(i => i.TitleId))
            excluded.Add(id);

        // POLYMORPHISM: Hangi strateji seçilirse seçilsin aynı Score metodu çağrılır.
        // Yeterli puan yoksa soğuk başlangıç, varsa hibrit yöntem kullanılır.
        RecommendationStrategy strategy =
            myRatings.Count < Constants.OnboardingMinRatings || _holder.Model == null
                ? new ColdStartStrategy()
                : new HybridStrategy();

        var results = new List<RecommendationDto>();
        foreach (var title in allTitles)
        {
            if (excluded.Contains(title.Id)) continue;
            results.Add(strategy.Score(title, context));
        }

        return results.OrderByDescending(r => r.Score).Take(count).ToList();
    }
}
