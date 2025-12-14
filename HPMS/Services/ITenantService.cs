using HPMS.Models;

namespace HPMS.Services
{
    public interface ITenantService
    {
        Task<TenantViewModel> GetTenantsAsync(TenantFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId);
        Task<List<Property>> GetPropertiesForUserAsync(HPMS.Areas.Identity.Data.UserRole userRole, string userId);
    }
}
