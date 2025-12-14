using HPMS.Models;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;

namespace HPMS.Services
{
    public class MaintenanceService : IMaintenanceService
    {
        private readonly ApplicationDbContext _context;

        public MaintenanceService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<MaintenanceViewModel> GetMaintenanceDataAsync(MaintenanceFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var query = GetFilteredMaintenanceQuery(filter, userRole, userId);

            var requests = await query
                .Select(w => new MaintenanceSummary
                {
                    RequestId = w.Id,
                    RequestDate = w.CreatedDate,
                    PropertyName = w.Property.Name,
                    UnitCode = "N/A",
                    TenantName = w.Tenant != null ? w.Tenant.Name : "N/A",
                    Description = w.Description,
                    Status = w.Status.ToString(),
                    Priority = w.Type,
                    AssignedToName = w.Technician != null ? w.Technician.Name : "Unassigned",
                    ScheduledDate = null,
                    CompletedDate = w.CompletedDate,
                    Cost = w.Cost
                })
                .OrderByDescending(w => w.RequestDate)
                .ToListAsync();

            var totalRequests = requests.Count;
            var pendingRequests = requests.Count(r => r.Status == "Pending" || r.Status == "WaitingApproval");
            var inProgressRequests = requests.Count(r => r.Status == "InProgress" || r.Status == "Approved");
            var completedRequests = requests.Count(r => r.Status == "Completed");
            var totalCost = requests.Where(r => r.Cost.HasValue).Sum(r => r.Cost.Value);

            // Technician workload
            var technicianWorkloads = requests
                .Where(r => !string.IsNullOrEmpty(r.AssignedToName) && r.AssignedToName != "Unassigned")
                .GroupBy(r => r.AssignedToName)
                .Select(g => new TechnicianWorkload
                {
                    TechnicianName = g.Key,
                    AssignedCount = g.Count(),
                    CompletedCount = g.Count(r => r.Status == "Completed"),
                    PendingCount = g.Count(r => r.Status != "Completed")
                })
                .OrderByDescending(t => t.AssignedCount)
                .ToList();

            return new MaintenanceViewModel
            {
                TotalRequests = totalRequests,
                PendingRequests = pendingRequests,
                InProgressRequests = inProgressRequests,
                CompletedRequests = completedRequests,
                TotalCost = totalCost,
                Requests = requests,
                TechnicianWorkloads = technicianWorkloads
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

        public async Task<List<ApplicationUser>> GetTechniciansAsync()
        {
            return await _context.Users
                .Where(u => u.Role == HPMS.Areas.Identity.Data.UserRole.Technician)
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        private IQueryable<WorkOrder> GetFilteredMaintenanceQuery(MaintenanceFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var query = _context.WorkOrders
                .Include(w => w.Property)
                .Include(w => w.Tenant)
                .Include(w => w.Technician)
                .AsQueryable();

            // Role-based filtering
            switch (userRole)
            {
                case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Owner:
                case HPMS.Areas.Identity.Data.UserRole.Manager:
                    query = query.Where(w => w.Property.OwnerId == userId);
                    break;
                case HPMS.Areas.Identity.Data.UserRole.PropertyOfficer:
                case HPMS.Areas.Identity.Data.UserRole.Supervisor:
                    var propertyIds = _context.Units
                        .Where(u => u.Property.OwnerId == userId)
                        .Select(u => u.PropertyId);
                    query = query.Where(w => propertyIds.Contains(w.PropertyId));
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Technician:
                    query = query.Where(w => w.TechnicianId == userId);
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Tenant:
                    query = query.Where(w => w.TenantId == userId);
                    break;
            }

            // Year filter
            if (filter.Year.HasValue)
            {
                query = query.Where(w => w.CreatedDate.Year == filter.Year.Value);
            }

            // Month filter
            if (filter.Month.HasValue)
            {
                query = query.Where(w => w.CreatedDate.Month == filter.Month.Value);
            }

            // District filter
            if (!string.IsNullOrEmpty(filter.District))
            {
                query = query.Where(w => w.Property.District == filter.District);
            }

            // Region filter
            if (!string.IsNullOrEmpty(filter.Region))
            {
                query = query.Where(w => w.Property.Region == filter.Region);
            }

            // Property filter
            if (filter.PropertyId.HasValue)
            {
                query = query.Where(w => w.PropertyId == filter.PropertyId.Value);
            }

            // Status filter
            if (!string.IsNullOrEmpty(filter.Status))
            {
                if (Enum.TryParse<WorkOrderStatus>(filter.Status, out var status))
                {
                    query = query.Where(w => w.Status == status);
                }
            }

            // Priority/Type filter
            if (!string.IsNullOrEmpty(filter.Priority))
            {
                query = query.Where(w => w.Type == filter.Priority);
            }

            // Assigned technician filter
            if (filter.AssignedToId.HasValue)
            {
                query = query.Where(w => w.TechnicianId == filter.AssignedToId.Value.ToString());
            }

            return query;
        }
    }
}
