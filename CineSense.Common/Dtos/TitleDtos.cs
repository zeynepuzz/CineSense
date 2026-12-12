namespace CineSense.Common.Dtos;

// DTO (Data Transfer Object): Katmanlar arasında veri taşıyan sade sınıflar.
// Entity'ler doğrudan View'a gönderilmez, bunun yerine DTO kullanılır.

// Liste ve kartlarda gösterilen kısa film/dizi bilgisi
public class TitleCardDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public TitleType Type { get; set; }
    public int? Year { get; set; }
    public string? PosterUrl { get; set; }
    public double WeightedRating { get; set; }
    public int RatingCount { get; set; }
}

public class CastDto
{
    public int PersonId { get; set; }
    public string Name { get; set; } = "";
    public string? Character { get; set; }
}

// Detay sayfasında gösterilen tüm bilgiler - FG-08
public class TitleDetailDto
{
    public int Id { get; set; }
    public int TmdbId { get; set; }
    public string Name { get; set; } = "";
    public TitleType Type { get; set; }
    public string? Overview { get; set; }
    public string? PosterUrl { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public int? RuntimeMin { get; set; }
    public int? SeasonCount { get; set; }
    public double AvgRating { get; set; }
    public int RatingCount { get; set; }
    public double WeightedRating { get; set; }
    public List<string> Genres { get; set; } = new();
    public List<string> Directors { get; set; } = new();
    public List<CastDto> Cast { get; set; } = new();
    public int ReviewCount { get; set; }
    public int? PositivePercent { get; set; }   // FG-17 duygu analizi özeti
}

public class GenreDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

// Arama ve filtreleme seçenekleri - FG-09, FG-10
public class TitleSearchDto
{
    public string? Query { get; set; }
    public int? GenreId { get; set; }
    public TitleType? Type { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public double? MinRating { get; set; }
    public double? MaxRating { get; set; }
    public SortOption Sort { get; set; } = SortOption.Puan;
}
