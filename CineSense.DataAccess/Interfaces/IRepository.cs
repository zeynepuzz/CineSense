using CineSense.Data.Entities;

namespace CineSense.DataAccess.Interfaces;

// SOLID - Interface Segregation (Arayüz Ayrımı):
// Okuma ve yazma işlemleri iki küçük arayüze ayrıldı. Sadece veri okuyan bir sınıf
// IReadRepository'ye bağlanabilir; ihtiyacı olmayan Add/Delete metotlarını görmek zorunda kalmaz.

// Sadece okuma işlemleri
public interface IReadRepository<T> where T : BaseEntity
{
    IQueryable<T> Query();          // Filtreli sorgu yazmak için (Where, OrderBy ...)
    T? GetById(int id);
    List<T> GetAll();
}

// Sadece yazma işlemleri
public interface IWriteRepository<T> where T : BaseEntity
{
    void Add(T entity);
    void Update(T entity);
    void Delete(T entity);          // Soft delete: IsDeleted = true yapar
    void Remove(T entity);          // Kalıcı silme (ara tablolar için)
    int Save();                     // Değişiklikleri veritabanına yazar
}

// Okuma + yazma: tüm tablolar için ortak veri erişim arayüzü.
// T: BaseEntity'den türeyen herhangi bir entity (User, Title, Review ...)
public interface IRepository<T> : IReadRepository<T>, IWriteRepository<T> where T : BaseEntity
{
}
