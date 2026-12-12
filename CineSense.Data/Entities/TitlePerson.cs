using CineSense.Common;

namespace CineSense.Data.Entities;

// Ara tablo: Bir kişinin bir filmdeki rolü (oyuncu / yönetmen)
public class TitlePerson : BaseEntity
{
    public int TitleId { get; set; }
    public Title Title { get; set; } = null!;

    public int PersonId { get; set; }
    public Person Person { get; set; } = null!;

    public PersonRole Role { get; set; }
    public string? CharacterName { get; set; }
    public int Order { get; set; }                      // Oyuncu sırası
}
