using HPMS.Models;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using System.Globalization;

namespace HPMS.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly ApplicationDbContext _context;

        public PaymentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PaymentViewModel> GetPaymentsAsync(PaymentFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var query = GetFilteredPaymentsQuery(filter, userRole, userId);

            var payments = await query
                .Select(p => new PaymentSummary
                {
                    PaymentId = p.Id,
                    Date = p.Date,
                    PropertyName = p.Property.Name,
                    UnitCode = p.Unit != null ? p.Unit.Code : "N/A",
                    TenantName = p.RentAgreement != null && p.RentAgreement.Tenant != null ? p.RentAgreement.Tenant.Name : "N/A",
                    Amount = p.Amount,
                    PaymentType = p.PaymentType,
                    PaymentChannel = p.PaymentChannel,
                    Status = p.Status,
                    ReferenceNumber = p.ReferenceNumber
                })
                .OrderByDescending(p => p.Date)
                .ToListAsync();

            var totalPayments = payments.Sum(p => p.Amount);
            var totalRent = payments.Where(p => p.PaymentType == "Rent").Sum(p => p.Amount);
            var totalDeposits = payments.Where(p => p.PaymentType == "Deposit").Sum(p => p.Amount);
            var totalServiceCharges = payments.Where(p => p.PaymentType == "ServiceCharge").Sum(p => p.Amount);

            var monthlyStats = payments
                .GroupBy(p => p.Date.Month)
                .Select(g => new MonthlyPaymentStats
                {
                    Month = g.Key,
                    MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key),
                    TotalAmount = g.Sum(p => p.Amount),
                    PaymentCount = g.Count()
                })
                .OrderBy(m => m.Month)
                .ToList();

            return new PaymentViewModel
            {
                TotalPayments = totalPayments,
                TotalRent = totalRent,
                TotalDeposits = totalDeposits,
                TotalServiceCharges = totalServiceCharges,
                PaymentCount = payments.Count,
                Payments = payments,
                MonthlyStats = monthlyStats
            };
        }

        public async Task<List<Property>> GetPropertiesForUserAsync(HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var query = _context.Properties.AsQueryable();

            switch (userRole)
            {
                case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Owner:
                    query = query.Where(p => p.OwnerId == userId);
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Manager:
                    query = query.Where(p => p.OwnerId == userId);
                    break;
                case HPMS.Areas.Identity.Data.UserRole.PropertyOfficer:
                case HPMS.Areas.Identity.Data.UserRole.Supervisor:
                    var propertyIds = await _context.Units
                        .Where(u => u.Property.OwnerId == userId)
                        .Select(u => u.PropertyId)
                        .Distinct()
                        .ToListAsync();
                    query = query.Where(p => propertyIds.Contains(p.Id));
                    break;
                default:
                    return new List<Property>();
            }

            return await query.OrderBy(p => p.Name).ToListAsync();
        }

        private IQueryable<Payment> GetFilteredPaymentsQuery(PaymentFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var query = _context.Payments
                .Include(p => p.Property)
                .Include(p => p.Unit)
                .Include(p => p.RentAgreement)
                    .ThenInclude(r => r.Tenant)
                .AsQueryable();

            // Role-based filtering
            switch (userRole)
            {
                case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Owner:
                case HPMS.Areas.Identity.Data.UserRole.Manager:
                    query = query.Where(p => p.Property.OwnerId == userId);
                    break;
                case HPMS.Areas.Identity.Data.UserRole.PropertyOfficer:
                case HPMS.Areas.Identity.Data.UserRole.Supervisor:
                    var paymentPropertyIds = _context.Units
                        .Where(u => u.Property.OwnerId == userId)
                        .Select(u => u.PropertyId);
                    query = query.Where(p => p.PropertyId != null && paymentPropertyIds.Contains(p.PropertyId.Value));
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Tenant:
                    query = query.Where(p => p.RentAgreement != null && p.RentAgreement.TenantId == userId);
                    break;
            }

            // Year filter
            if (filter.Year.HasValue)
            {
                query = query.Where(p => p.Date.Year == filter.Year.Value);
            }

            // Month filter
            if (filter.Month.HasValue)
            {
                query = query.Where(p => p.Date.Month == filter.Month.Value);
            }

            // Month range filter
            if (filter.StartMonth.HasValue && filter.EndMonth.HasValue)
            {
                query = query.Where(p => p.Date.Month >= filter.StartMonth.Value && p.Date.Month <= filter.EndMonth.Value);
            }

            // District filter
            if (!string.IsNullOrEmpty(filter.District))
            {
                query = query.Where(p => p.Property.District == filter.District);
            }

            // Region filter
            if (!string.IsNullOrEmpty(filter.Region))
            {
                query = query.Where(p => p.Property.Region == filter.Region);
            }

            // Property filter
            if (filter.PropertyId.HasValue)
            {
                query = query.Where(p => p.PropertyId == filter.PropertyId.Value);
            }

            // Status filter
            if (!string.IsNullOrEmpty(filter.PaymentStatus))
            {
                query = query.Where(p => p.Status == filter.PaymentStatus);
            }

            // Payment type filter
            if (!string.IsNullOrEmpty(filter.PaymentType))
            {
                query = query.Where(p => p.PaymentType == filter.PaymentType);
            }

            return query;
        }
    }
}
