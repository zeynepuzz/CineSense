using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CineSense.DataAccess.Repositories;

// IRepository<T> arayüzünün EF Core ile yazılmış genel uygulaması.
// INHERITANCE: Diğer tüm repository sınıfları bundan türer (örn. TitleRepository : Repository<Title>).
// Generic (T): Aynı kod 17 tablo için tekrar yazılmadan kullanılır.
// protected alanlar: Sadece bu sınıf ve ondan türeyen sınıflar erişebilir (erişim belirleyici).
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly CineSenseContext _context;
    protected readonly DbSet<T> _set;

    public Repository(CineSenseContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }

    public IQueryable<T> Query() => _set;

    public T? GetById(int id) => _set.FirstOrDefault(x => x.Id == id);

    public List<T> GetAll() => _set.ToList();

    public void Add(T entity)
    {
        entity.CreatedDate = DateTime.Now;
        _set.Add(entity);
    }

    public void Update(T entity)
    {
        entity.UpdatedDate = DateTime.Now;
        _set.Update(entity);
    }

    public void Delete(T entity)
    {
        entity.IsDeleted = true;
        entity.UpdatedDate = DateTime.Now;
        _set.Update(entity);
    }

    public void Remove(T entity) => _set.Remove(entity);

    public int Save() => _context.SaveChanges();
}
