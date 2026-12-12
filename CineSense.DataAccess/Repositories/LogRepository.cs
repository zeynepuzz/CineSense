using CineSense.Common;
using CineSense.Common.Logging;
using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

// Log tablosuna erişim. Ayrıca Common katmanındaki log servisinin kullandığı ILogStore arayüzünü uygular.
public class LogRepository : Repository<Log>, ILogRepository, ILogStore
{
    public LogRepository(CineSenseContext context) : base(context) { }

    public void Write(LogLevelType level, string message, int? userId, string? path)
    {
        Add(new Log { Level = level, Message = message, UserId = userId, Path = path });
        Save();
    }
}
