using HPMS.Models;

namespace HPMS.Services
{
    public interface IMaintenanceService
    {
        Task<MaintenanceViewModel> GetMaintenanceDataAsync(MaintenanceFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId);
        Task<List<Property>> GetPropertiesForUserAsync(HPMS.Areas.Identity.Data.UserRole userRole, string userId);
        Task<List<ApplicationUser>> GetTechniciansAsync();
    }
}
