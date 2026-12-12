using CineSense.Data;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.DataAccess.Repositories;

public class ReportRepository : Repository<Report>, IReportRepository
{
    public ReportRepository(CineSenseContext context) : base(context) { }
}
