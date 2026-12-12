using CineSense.Data.Entities;

namespace CineSense.DataAccess.Interfaces;

public interface ITitleRepository : IRepository<Title>
{
    Title? GetDetail(int id);           // Türler ve kişilerle birlikte getirir
    Title? GetByTmdbId(int tmdbId);
    List<Title> GetAllWithFeatures();   // Benzerlik hesabı için türler ve kişilerle birlikte
}
