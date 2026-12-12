namespace CineSense.Common.Logging;

// Log kaydının nereye yazılacağını soyutlar.
// Common katmanı veritabanını bilmez; bu arayüzü DataAccess katmanındaki LogRepository uygular.
public interface ILogStore
{
    void Write(LogLevelType level, string message, int? userId, string? path);
}
