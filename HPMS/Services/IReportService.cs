using HPMS.Models;

namespace HPMS.Services
{
    public interface IReportService
    {
        Task<ReportViewModel> GenerateReportAsync(ReportFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId);
        Task<List<Property>> GetPropertiesForUserAsync(HPMS.Areas.Identity.Data.UserRole userRole, string userId);
        Task<byte[]> GeneratePdfReportAsync(ReportViewModel report);
    }
}
