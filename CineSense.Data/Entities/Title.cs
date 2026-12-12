using CineSense.Common;

namespace CineSense.Data.Entities;

// Bir film veya dizi kaydı
public class Title : BaseEntity
{
    public int TmdbId { get; set; }                     // TMDB'deki numarası (benzersiz)
    public string Name { get; set; } = "";
    public TitleType Type { get; set; }
    public string? Overview { get; set; }
    public string? PosterUrl { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public int? RuntimeMin { get; set; }
    public int? SeasonCount { get; set; }
    public double AvgRating { get; set; }               // Basit ortalama
    public int RatingCount { get; set; }                // Oy sayısı
    public double WeightedRating { get; set; }          // Bayesian ağırlıklı puan (FG-13)
    public double Popularity { get; set; }

    public List<TitleGenre> TitleGenres { get; set; } = new();
    public List<TitlePerson> TitlePeople { get; set; } = new();
    public List<Rating> Ratings { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
}
