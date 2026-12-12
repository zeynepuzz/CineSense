namespace CineSense.Data.Entities;

// Ara tablo: Title ile Genre arasındaki çoka-çok (N-N) ilişki
public class TitleGenre : BaseEntity
{
    public int TitleId { get; set; }
    public Title Title { get; set; } = null!;

    public int GenreId { get; set; }
    public Genre Genre { get; set; } = null!;
}
