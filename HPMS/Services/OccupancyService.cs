using HPMS.Areas.Identity.Data;
using HPMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Services
{
    public interface IOccupancyService
    {
        Task<OccupancyViewModel> GetOccupancyDataAsync(OccupancyFilter filter, string userId, Areas.Identity.Data.UserRole role);
        Task<List<PropertyOccupancy>> GetPropertyOccupancyAsync(OccupancyFilter filter, string userId, Areas.Identity.Data.UserRole role);
        Task<List<UnitDetail>> GetUnitDetailsAsync(OccupancyFilter filter, string userId, Areas.Identity.Data.UserRole role);
    }

    public class OccupancyService : IOccupancyService
    {
        private readonly ApplicationDbContext _context;

        public OccupancyService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<OccupancyViewModel> GetOccupancyDataAsync(OccupancyFilter filter, string userId, Areas.Identity.Data.UserRole role)
        {
            var query = GetFilteredPropertiesQuery(filter, userId, role);

            var properties = await query
                .Include(p => p.Units)
                    .ThenInclude(u => u.Tenant)
                .Include(p => p.Owner)
                .ToListAsync();

            var allUnits = properties.SelectMany(p => p.Units).ToList();

            var viewModel = new OccupancyViewModel
            {
                TotalUnits = allUnits.Count,
                OccupiedUnits = allUnits.Count(u => u.Status == UnitStatus.Occupied),
                VacantUnits = allUnits.Count(u => u.Status == UnitStatus.Vacant),
                MaintenanceUnits = allUnits.Count(u => u.Status == UnitStatus.Maintenance)
            };

            viewModel.OccupancyRate = viewModel.TotalUnits > 0 
                ? (decimal)viewModel.OccupiedUnits / viewModel.TotalUnits * 100 
                : 0;

            viewModel.PropertiesOccupancy = properties.Select(p => new PropertyOccupancy
            {
                PropertyId = p.Id,
                PropertyName = p.Name,
                District = p.District,
                TotalUnits = p.Units.Count,
                OccupiedUnits = p.Units.Count(u => u.Status == UnitStatus.Occupied),
                VacantUnits = p.Units.Count(u => u.Status == UnitStatus.Vacant),
                OccupancyRate = p.Units.Count > 0 
                    ? (decimal)p.Units.Count(u => u.Status == UnitStatus.Occupied) / p.Units.Count * 100 
                    : 0
            }).ToList();

            viewModel.UnitDetails = await GetUnitDetailsAsync(filter, userId, role);

            return viewModel;
        }

        public async Task<List<PropertyOccupancy>> GetPropertyOccupancyAsync(OccupancyFilter filter, string userId, Areas.Identity.Data.UserRole role)
        {
            var query = GetFilteredPropertiesQuery(filter, userId, role);

            var properties = await query
                .Include(p => p.Units)
                .ToListAsync();

            return properties.Select(p => new PropertyOccupancy
            {
                PropertyId = p.Id,
                PropertyName = p.Name,
                District = p.District,
                TotalUnits = p.Units.Count,
                OccupiedUnits = p.Units.Count(u => u.Status == UnitStatus.Occupied),
                VacantUnits = p.Units.Count(u => u.Status == UnitStatus.Vacant),
                OccupancyRate = p.Units.Count > 0 
                    ? (decimal)p.Units.Count(u => u.Status == UnitStatus.Occupied) / p.Units.Count * 100 
                    : 0
            }).ToList();
        }

        public async Task<List<UnitDetail>> GetUnitDetailsAsync(OccupancyFilter filter, string userId, Areas.Identity.Data.UserRole role)
        {
            var query = GetFilteredPropertiesQuery(filter, userId, role);

            var units = await query
                .SelectMany(p => p.Units.Select(u => new UnitDetail
                {
                    UnitId = u.Id,
                    UnitCode = u.Code,
                    PropertyName = p.Name,
                    District = p.District,
                    Rent = u.Rent,
                    Status = u.Status.ToString(),
                    TenantName = u.Tenant != null ? u.Tenant.Name : null
                }))
                .ToListAsync();

            // Get occupancy dates from RentAgreements
            var unitIds = units.Select(u => u.UnitId).ToList();
            var agreements = await _context.RentAgreements
                .Where(ra => unitIds.Contains(ra.UnitId) && ra.Status == "Active")
                .Select(ra => new { ra.UnitId, ra.StartDate })
                .ToListAsync();

            foreach (var unit in units)
            {
                var agreement = agreements.FirstOrDefault(a => a.UnitId == unit.UnitId);
                if (agreement != null)
                {
                    unit.OccupiedSince = agreement.StartDate;
                }
            }

            // Apply unit status filter
            if (!string.IsNullOrEmpty(filter.UnitStatus))
            {
                units = units.Where(u => u.Status.Equals(filter.UnitStatus, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return units;
        }

        private IQueryable<Property> GetFilteredPropertiesQuery(OccupancyFilter filter, string userId, Areas.Identity.Data.UserRole role)
        {
            var query = _context.Properties.AsQueryable();

            // Role-based filtering
            query = role switch
            {
                Areas.Identity.Data.UserRole.PropertyOfficer => query.Where(p => p.SiteAssignedId.ToString() == userId),
                Areas.Identity.Data.UserRole.Supervisor => query.Where(p => p.SiteAssigned != null && p.SiteAssigned.SupervisorId == userId),
                Areas.Identity.Data.UserRole.Owner => query.Where(p => p.OwnerId == userId),
                _ => query // SuperAdmin and Manager see all
            };

            // Apply filters
            if (filter.PropertyId.HasValue)
            {
                query = query.Where(p => p.Id == filter.PropertyId.Value);
            }

            if (!string.IsNullOrEmpty(filter.District))
            {
                query = query.Where(p => p.District == filter.District);
            }

            if (!string.IsNullOrEmpty(filter.Region))
            {
                query = query.Where(p => p.Region == filter.Region);
            }

            return query;
        }
    }
}
