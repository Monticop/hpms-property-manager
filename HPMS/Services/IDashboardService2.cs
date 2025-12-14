// Services/IDashboardService.cs
using HPMS.Areas.Identity.Data;

namespace HPMS.Services
{
    public interface IDashboardService
    {
        Task<DashboardViewModel> GetDashboardDataAsync(string userId, UserRole role);
        Task<int> GetVacantUnitsCountAsync(string propertyOfficerId = null);
        Task<int> GetPendingApprovalsCountAsync(string userId, UserRole role);
    }
}