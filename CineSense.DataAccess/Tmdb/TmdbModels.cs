using System.Text.Json.Serialization;

namespace CineSense.DataAccess.Tmdb;

// TMDB API'sinden gelen JSON cevaplarının C# karşılıkları.
// [JsonPropertyName] ile JSON'daki alan adı C# özelliğine eşlenir.

public class TmdbListResponse
{
    [JsonPropertyName("results")] public List<TmdbItem> Results { get; set; } = new();
}

public class TmdbItem
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("title")] public string? Title { get; set; }          // filmlerde
    [JsonPropertyName("name")] public string? Name { get; set; }            // dizilerde
    [JsonPropertyName("overview")] public string? Overview { get; set; }
    [JsonPropertyName("poster_path")] public string? PosterPath { get; set; }
    [JsonPropertyName("release_date")] public string? ReleaseDate { get; set; }
    [JsonPropertyName("first_air_date")] public string? FirstAirDate { get; set; }
    [JsonPropertyName("popularity")] public double Popularity { get; set; }
    [JsonPropertyName("media_type")] public string? MediaType { get; set; }
    [JsonPropertyName("genre_ids")] public List<int> GenreIds { get; set; } = new();
}

public class TmdbDetail : TmdbItem
{
    [JsonPropertyName("runtime")] public int? Runtime { get; set; }
    [JsonPropertyName("number_of_seasons")] public int? NumberOfSeasons { get; set; }
    [JsonPropertyName("genres")] public List<TmdbGenre> Genres { get; set; } = new();
    [JsonPropertyName("created_by")] public List<TmdbPerson> CreatedBy { get; set; } = new();
    [JsonPropertyName("credits")] public TmdbCredits? Credits { get; set; }
}

public class TmdbGenre
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
}

public class TmdbGenreResponse
{
    [JsonPropertyName("genres")] public List<TmdbGenre> Genres { get; set; } = new();
}

public class TmdbCredits
{
    [JsonPropertyName("cast")] public List<TmdbPerson> Cast { get; set; } = new();
    [JsonPropertyName("crew")] public List<TmdbPerson> Crew { get; set; } = new();
}

public class TmdbPerson
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("character")] public string? Character { get; set; }
    [JsonPropertyName("job")] public string? Job { get; set; }
    [JsonPropertyName("order")] public int Order { get; set; }
    [JsonPropertyName("profile_path")] public string? ProfilePath { get; set; }
}
