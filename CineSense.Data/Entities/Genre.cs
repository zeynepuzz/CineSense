namespace CineSense.Data.Entities;

public class Genre : BaseEntity
{
    public int TmdbId { get; set; }
    public string Name { get; set; } = "";

    public List<TitleGenre> TitleGenres { get; set; } = new();
}
