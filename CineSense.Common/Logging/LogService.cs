namespace CineSense.Common.Logging;

// Hata ve önemli olayları (giriş, silme, raporlama) kaydeden log servisi - FOG-18
public interface ILogService
{
    void Info(string message, int? userId = null, string? path = null);
    void Warning(string message, int? userId = null, string? path = null);
    void Error(string message, int? userId = null, string? path = null);
}

public class LogService : ILogService
{
    private readonly ILogStore _store;

    public LogService(ILogStore store) => _store = store;

    public void Info(string message, int? userId = null, string? path = null) =>
        _store.Write(LogLevelType.Bilgi, message, userId, path);

    public void Warning(string message, int? userId = null, string? path = null) =>
        _store.Write(LogLevelType.Uyari, message, userId, path);

    public void Error(string message, int? userId = null, string? path = null) =>
        _store.Write(LogLevelType.Hata, message, userId, path);
}
