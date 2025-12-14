using HPMS.Models;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;

namespace HPMS.Services
{
    public class TenantService : ITenantService
    {
        private readonly ApplicationDbContext _context;

        public TenantService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<TenantViewModel> GetTenantsAsync(TenantFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var query = GetFilteredTenantsQuery(filter, userRole, userId);

            var tenants = await query
                .Select(ra => new TenantSummary
                {
                    TenantId = ra.TenantId,
                    TenantName = ra.Tenant.Name,
                    Email = ra.Tenant.Email,
                    Phone = ra.Tenant.PhoneNumber ?? "",
                    PropertyName = ra.Unit.Property.Name,
                    UnitCode = ra.Unit.Code,
                    RentAmount = ra.RentAmount,
                    LeaseStart = ra.StartDate,
                    LeaseEnd = ra.EndDate,
                    Status = ra.Status,
                    TotalPaid = 0, // Will calculate separately
                    OutstandingBalance = 0, // Will calculate separately
                    DaysUntilLeaseEnd = (int)(ra.EndDate - DateTime.Now).TotalDays
                })
                .OrderBy(t => t.PropertyName)
                .ThenBy(t => t.UnitCode)
                .ToListAsync();

            // Calculate payments for each tenant
            foreach (var tenant in tenants)
            {
                var payments = await _context.Payments
                    .Where(p => p.RentAgreement != null && p.RentAgreement.TenantId == tenant.TenantId && p.Status == "Completed")
                    .SumAsync(p => p.Amount);
                
                tenant.TotalPaid = payments;
                
                // Calculate outstanding (simplified - would need more complex logic for actual system)
                var agreement = await _context.RentAgreements
                    .FirstOrDefaultAsync(ra => ra.TenantId == tenant.TenantId && ra.Status == "Active");
                
                if (agreement != null)
                {
                    var monthsElapsed = (DateTime.Now - agreement.StartDate).Days / 30;
                    var expectedTotal = agreement.RentAmount * monthsElapsed;
                    tenant.OutstandingBalance = Math.Max(0, expectedTotal - tenant.TotalPaid);
                }
            }

            var totalTenants = tenants.Count;
            var activeTenants = tenants.Count(t => t.Status == "Active");
            var inactiveTenants = tenants.Count(t => t.Status != "Active");
            var totalOutstanding = tenants.Sum(t => t.OutstandingBalance);

            return new TenantViewModel
            {
                TotalTenants = totalTenants,
                ActiveTenants = activeTenants,
                InactiveTenants = inactiveTenants,
                TotalOutstanding = totalOutstanding,
                Tenants = tenants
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
                case HPMS.Areas.Identity.Data.UserRole.Manager:
                    query = query.Where(p => p.OwnerId == userId);
                    break;
                case HPMS.Areas.Identity.Data.UserRole.PropertyOfficer:
                case HPMS.Areas.Identity.Data.UserRole.Supervisor:
                    var propertyIds = _context.Units
                        .Where(u => u.Property.OwnerId == userId)
                        .Select(u => u.PropertyId);
                    query = query.Where(p => propertyIds.Contains(p.Id));
                    break;
                default:
                    return new List<Property>();
            }

            return await query.OrderBy(p => p.Name).ToListAsync();
        }

        private IQueryable<RentAgreement> GetFilteredTenantsQuery(TenantFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var query = _context.RentAgreements
                .Include(ra => ra.Tenant)
                .Include(ra => ra.Unit)
                    .ThenInclude(u => u.Property)
                .AsQueryable();

            // Role-based filtering
            switch (userRole)
            {
                case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Owner:
                case HPMS.Areas.Identity.Data.UserRole.Manager:
                    query = query.Where(ra => ra.Unit.Property.OwnerId == userId);
                    break;
                case HPMS.Areas.Identity.Data.UserRole.PropertyOfficer:
                case HPMS.Areas.Identity.Data.UserRole.Supervisor:
                    var propertyIds = _context.Units
                        .Where(u => u.Property.OwnerId == userId)
                        .Select(u => u.PropertyId);
                    query = query.Where(ra => propertyIds.Contains(ra.Unit.PropertyId));
                    break;
            }

            // District filter
            if (!string.IsNullOrEmpty(filter.District))
            {
                query = query.Where(ra => ra.Unit.Property.District == filter.District);
            }

            // Region filter
            if (!string.IsNullOrEmpty(filter.Region))
            {
                query = query.Where(ra => ra.Unit.Property.Region == filter.Region);
            }

            // Property filter
            if (filter.PropertyId.HasValue)
            {
                query = query.Where(ra => ra.Unit.PropertyId == filter.PropertyId.Value);
            }

            // Status filter
            if (!string.IsNullOrEmpty(filter.Status))
            {
                query = query.Where(ra => ra.Status == filter.Status);
            }

            // Active agreement filter
            if (filter.HasActiveAgreement == true)
            {
                query = query.Where(ra => ra.Status == "Active");
            }

            return query;
        }
    }
}
