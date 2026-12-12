namespace CineSense.Business.Services;

// Kullanıcının "son baktığı içerikler" ve "son aramaları" (uygulama açık olduğu sürece bellekte tutulur).
// Ders konusu veri yapılarının kullanımı:
//   - Stack (Yığın): Son giren ilk çıkar (LIFO). En son bakılan içerik listenin en üstünde görünür.
//   - LinkedList (Bağlı liste): Başa ekleme ve aradan silme hızlıdır. Son aramalarda tekrar edeni
//     aradan çıkarıp başa eklemek ve en eskiyi sondan silmek için kullanılır.
public interface IHistoryService
{
    void AddViewed(int userId, int titleId);
    List<int> GetViewed(int userId);
    void AddSearch(int userId, string query);
    List<string> GetSearches(int userId);
}

public class HistoryService : IHistoryService
{
    private const int MaxViewed = 12;
    private const int MaxSearches = 5;

    // ENCAPSULATION (Kapsülleme): Veriler private; dışarıdan sadece public metotlarla erişilir.
    private readonly Dictionary<int, Stack<int>> _viewed = new();
    private readonly Dictionary<int, LinkedList<string>> _searches = new();
    private readonly object _lock = new();   // Aynı anda gelen isteklerde veri bozulmasın

    public void AddViewed(int userId, int titleId)
    {
        lock (_lock)
        {
            if (!_viewed.TryGetValue(userId, out var stack))
            {
                stack = new Stack<int>();
                _viewed[userId] = stack;
            }

            // Aynı içerik zaten yığındaysa onu çıkarıp yığını yeniden kur (en üste taşınacak)
            if (stack.Contains(titleId))
            {
                var items = stack.Where(id => id != titleId).Reverse().ToList();  // alttan üste sıra
                stack.Clear();
                foreach (var id in items) stack.Push(id);
            }

            stack.Push(titleId);   // En üste ekle

            // Sınırı aşarsa en alttaki (en eski) elemanı at
            if (stack.Count > MaxViewed)
            {
                var keep = stack.Take(MaxViewed).Reverse().ToList();
                stack.Clear();
                foreach (var id in keep) stack.Push(id);
            }
        }
    }

    // Yığını üstten alta doğru döndürür: en son bakılan ilk sırada
    public List<int> GetViewed(int userId)
    {
        lock (_lock)
        {
            return _viewed.TryGetValue(userId, out var stack) ? stack.ToList() : new List<int>();
        }
    }

    public void AddSearch(int userId, string query)
    {
        query = query.Trim();
        if (query.Length == 0) return;
        lock (_lock)
        {
            if (!_searches.TryGetValue(userId, out var list))
            {
                list = new LinkedList<string>();
                _searches[userId] = list;
            }
            list.Remove(query);                              // Daha önce arandıysa aradan çıkar
            list.AddFirst(query);                            // Başa ekle
            if (list.Count > MaxSearches) list.RemoveLast(); // En eskisini sondan sil
        }
    }

    public List<string> GetSearches(int userId)
    {
        lock (_lock)
        {
            return _searches.TryGetValue(userId, out var list) ? list.ToList() : new List<string>();
        }
    }
}
