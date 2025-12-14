using HPMS.Models;

namespace HPMS.Services
{
    public interface IPaymentService
    {
        Task<PaymentViewModel> GetPaymentsAsync(PaymentFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId);
        Task<List<Property>> GetPropertiesForUserAsync(HPMS.Areas.Identity.Data.UserRole userRole, string userId);
    }
}
