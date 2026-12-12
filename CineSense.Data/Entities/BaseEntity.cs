namespace CineSense.Data.Entities;

// Tüm tabloların ortak alanları. Her entity bu sınıftan türer.
// ABSTRACTION: abstract sınıf; tek başına nesnesi oluşturulamaz, sadece miras alınır.
// INHERITANCE: User, Title, Review ... hepsi ": BaseEntity" ile bu alanları miras alır (kod tekrarı yok).
public abstract class BaseEntity
{
    public int Id { get; set; }                                  // Birincil anahtar (PK)
    public DateTime CreatedDate { get; set; } = DateTime.Now;     // Kayıt tarihi
    public DateTime? UpdatedDate { get; set; }                    // Son güncelleme tarihi
    public bool IsDeleted { get; set; }                           // Soft delete: silinen kayıt gizlenir, veritabanından kalkmaz
}
