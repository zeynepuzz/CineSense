using CineSense.Business.Algorithms;
using CineSense.Business.Services;
using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;

namespace CineSense.Business.Recommendation;

// Öneri hesabı için gerekli bilgiler (kullanıcının beğenileri, model, içerik özellikleri)
public class RecommendationContext
{
    public int UserId { get; set; }
    public MatrixFactorization? Model { get; set; }
    public List<int> LikedTitleIds { get; set; } = new();                 // 7 ve üzeri puan verdikleri
    public HashSet<string> FavoriteGenres { get; set; } = new();          // "g:28" biçiminde
    public Dictionary<int, HashSet<string>> Features { get; set; } = new(); // içerik id -> özellik kümesi
    public Dictionary<int, string> TitleNames { get; set; } = new();
}

// ABSTRACTION (Soyutlama): "Bir içeriğe öneri skoru ver" işinin ne olduğunu tanımlar, nasıl yapılacağını
// alt sınıflara bırakır. abstract sınıftan doğrudan nesne oluşturulamaz.
//
// SOLID - Open/Closed: Yeni bir öneri yöntemi eklemek için bu sınıftan türeyen yeni bir sınıf yazılır;
// RecommendationService'in kodu değişmez (değişime kapalı, genişlemeye açık).
//
// SOLID - Liskov Substitution: HybridStrategy ve ColdStartStrategy, RecommendationStrategy'nin
// beklendiği her yerde kullanılabilir; ikisi de aynı sözleşmeye uyar (0-1 arası skor döndürür).
public abstract class RecommendationStrategy
{
    public abstract string Name { get; }

    // POLYMORPHISM (Çok biçimlilik): Her alt sınıf bu metodu kendine göre doldurur (override)
    public abstract RecommendationDto Score(Title candidate, RecommendationContext context);

    // INHERITANCE (Kalıtım): Ortak yardımcı metot; alt sınıflar miras alır.
    // protected: sadece bu sınıf ve alt sınıfları erişebilir (erişim belirleyici).
    protected static double AverageSimilarityToLiked(int titleId, RecommendationContext context)
    {
        if (context.LikedTitleIds.Count == 0) return 0;
        double total = 0;
        foreach (var likedId in context.LikedTitleIds)
            total += Similarity.Jaccard(context.Features[titleId], context.Features[likedId]);
        return total / context.LikedTitleIds.Count;
    }
}

// Yeterli puanı olan üye için: Skor = 0,7 × model tahmini + 0,3 × beğenilenlere benzerlik (FG-26)
public class HybridStrategy : RecommendationStrategy
{
    public override string Name => "Hibrit (Matrix Factorization + içerik benzerliği)";

    public override RecommendationDto Score(Title candidate, RecommendationContext context)
    {
        double predicted = context.Model!.Predict(context.UserId, candidate.Id);   // 1-10
        double normalized = (predicted - 1) / 9.0;                                   // 0-1 aralığına
        double similarity = AverageSimilarityToLiked(candidate.Id, context);

        // Açıklama için en benzer beğenilen içeriği bul
        int mostSimilarId = 0;
        double best = 0;
        foreach (var likedId in context.LikedTitleIds)
        {
            double s = Similarity.Jaccard(context.Features[candidate.Id], context.Features[likedId]);
            if (s > best) { best = s; mostSimilarId = likedId; }
        }

        return new RecommendationDto
        {
            Title = TitleService.ToCard(candidate),
            Score = Constants.ModelWeight * normalized + Constants.SimilarityWeight * similarity,
            Reason = mostSimilarId != 0
                ? $"\"{context.TitleNames[mostSimilarId]}\" beğendiğin için · tahmini puan {predicted:0.0}"
                : $"Benzer zevkteki kullanıcılar beğendi · tahmini puan {predicted:0.0}"
        };
    }
}

// Yeni üye (5'ten az puan) için soğuk başlangıç: favori türler + benzerlik + ağırlıklı puan (FG-28)
public class ColdStartStrategy : RecommendationStrategy
{
    public override string Name => "Soğuk başlangıç (favori türler)";

    public override RecommendationDto Score(Title candidate, RecommendationContext context)
    {
        int matchingGenres = 0;
        foreach (var feature in context.Features[candidate.Id])
            if (context.FavoriteGenres.Contains(feature)) matchingGenres++;

        double genreMatch = context.FavoriteGenres.Count == 0 ? 0 : (double)matchingGenres / context.FavoriteGenres.Count;
        double similarity = AverageSimilarityToLiked(candidate.Id, context);
        double quality = candidate.WeightedRating / 10.0;

        return new RecommendationDto
        {
            Title = TitleService.ToCard(candidate),
            Score = 0.4 * genreMatch + 0.3 * similarity + 0.3 * quality,
            Reason = genreMatch > 0 ? "Favori türlerine uygun" : "Yüksek puanlı ve popüler"
        };
    }
}
