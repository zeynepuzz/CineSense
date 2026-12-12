namespace CineSense.Common;

// Uygulama genelinde kullanılan sabitler
public static class Constants
{
    // Bayesian ağırlıklı puan için minimum oy eşiği (m) - FG-13
    public const int MinVotesForWeightedRating = 3;

    // Spoiler sayılması için gereken olasılık eşiği - FG-15
    public const double SpoilerThreshold = 0.6;

    // Yeni üyenin başlangıç ekranında puanlaması gereken içerik sayısı - FG-28
    public const int OnboardingMinRatings = 5;

    // Öneri skorunda model ve benzerlik ağırlıkları - FG-26
    public const double ModelWeight = 0.7;
    public const double SimilarityWeight = 0.3;

    // Önbellek süresi (dakika) - FOG-02
    public const int CacheMinutes = 10;

    public const string AdminRole = "Admin";

    // Rapor gerekçeleri - FG-18
    public static readonly string[] ReportReasons =
    {
        "Spoiler işaretlenmemiş",
        "Hakaret / küfür",
        "Spam veya reklam",
        "Konuyla ilgisiz",
        "Diğer"
    };
}
