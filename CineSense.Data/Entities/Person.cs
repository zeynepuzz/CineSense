namespace CineSense.Data.Entities;

// Oyuncu veya yönetmen
public class Person : BaseEntity
{
    public int TmdbId { get; set; }
    public string Name { get; set; } = "";
    public string? PhotoUrl { get; set; }

    public List<TitlePerson> TitlePeople { get; set; } = new();
}
