// Services/DashboardService2.cs
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using HPMS;

namespace HPMS.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly ApplicationDbContext _context;

        public DashboardService(ApplicationDbContext context)
        {
            _context = context;
        }

        // FIXED: Use the correct UserRole type
        public async Task<DashboardViewModel> GetDashboardDataAsync(string userId, UserRole role)
        {
            var model = new DashboardViewModel();
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            switch (role)
            {
                case UserRole.SuperAdmin:
                    // SuperAdmin logic
                    model.TotalProperties = await _context.Properties.CountAsync();
                    model.OccupiedUnits = await _context.Units.CountAsync(u => u.Status == UnitStatus.Occupied);
                    model.VacantUnits = await _context.Units.CountAsync(u => u.Status == UnitStatus.Vacant);
                    model.PendingMaintenance = await _context.WorkOrders.CountAsync(wo => wo.Status == WorkOrderStatus.Pending);
                    model.PendingApprovals = await _context.WorkOrders.CountAsync(wo => wo.Status == WorkOrderStatus.WaitingApproval);
                    
                    // Additional metrics for SuperAdmin
                    model.MonthlyRevenue = await _context.Payments
                        .Where(p => p.Date.Month == currentMonth && p.Date.Year == currentYear)
                        .SumAsync(p => p.Amount);

                    // Outstanding arrears not modeled directly; set to 0 for now
                    model.OutstandingArrears = 0m;
                    
                    model.TotalStaff = await _context.Users.CountAsync(u => 
                        u.Role == Areas.Identity.Data.UserRole.PropertyOfficer || 
                        u.Role == Areas.Identity.Data.UserRole.Supervisor ||
                        u.Role == Areas.Identity.Data.UserRole.Technician);
                    
                    // Overdue rentals requires payment schedule; set to 0 for now
                    model.OverdueRentals = 0;
                    
                    // Calculate expenses
                    model.CompanyExpenses = await _context.Expenses
                        .Where(e => e.RecordedDate.Month == currentMonth && e.RecordedDate.Year == currentYear)
                        .SumAsync(e => e.Amount);
                    
                    model.NetCompanyProfit = model.MonthlyRevenue - model.CompanyExpenses;
                    break;

                case UserRole.Manager:
                    // Manager logic
                    model.TotalProperties = await _context.Properties.CountAsync();
                    model.OccupiedUnits = await _context.Units.CountAsync(u => u.Status == UnitStatus.Occupied);
                    model.VacantUnits = await _context.Units.CountAsync(u => u.Status == UnitStatus.Vacant);
                    model.PendingMaintenance = await _context.WorkOrders.CountAsync(wo => wo.Status == WorkOrderStatus.Pending);
                    model.PendingApprovals = await _context.WorkOrders.CountAsync(wo => wo.Status == WorkOrderStatus.WaitingApproval && wo.Cost >= 100000 && wo.Cost <= 250000);
                    
                    // Additional metrics for Manager
                    model.MonthlyRevenue = await _context.Payments
                        .Where(p => p.Date.Month == currentMonth && p.Date.Year == currentYear)
                        .SumAsync(p => p.Amount);
                    
                    model.TotalStaff = await _context.Users.CountAsync(u => 
                        u.Role == Areas.Identity.Data.UserRole.PropertyOfficer || 
                        u.Role == Areas.Identity.Data.UserRole.Supervisor ||
                        u.Role == Areas.Identity.Data.UserRole.Technician);
                    
                    model.OverdueRentals = 0;
                    
                    model.CompanyExpenses = await _context.Expenses
                        .Where(e => e.RecordedDate.Month == currentMonth && e.RecordedDate.Year == currentYear)
                        .SumAsync(e => e.Amount);
                    
                    model.NetCompanyProfit = model.MonthlyRevenue - model.CompanyExpenses;
                    break;

                case UserRole.PropertyOfficer:
                    // Property Officer logic
                    var assignedProperties = await _context.Properties
                        .Where(p => p.SiteAssignedId.ToString() == userId)
                        .Select(p => p.Id)
                        .ToListAsync();

                    model.TotalProperties = assignedProperties.Count;
                    model.OccupiedUnits = await _context.Units.CountAsync(u => assignedProperties.Contains(u.PropertyId) && u.Status == UnitStatus.Occupied);
                    model.VacantUnits = await _context.Units.CountAsync(u => assignedProperties.Contains(u.PropertyId) && u.Status == UnitStatus.Vacant);
                    model.PendingMaintenance = await _context.WorkOrders.CountAsync(wo => assignedProperties.Contains(wo.PropertyId) && wo.Status == WorkOrderStatus.Pending);
                    
                    // Additional metrics for Property Officer
                    model.MonthlyRevenue = await _context.Payments
                        .Where(p => assignedProperties.Contains(p.PropertyId ?? 0) && 
                                   p.Date.Month == currentMonth && 
                                   p.Date.Year == currentYear)
                        .SumAsync(p => p.Amount);
                    
                    model.OverdueRentals = 0;
                    break;

                case UserRole.Owner:
                    // Owner logic
                    var ownedProperties = await _context.Properties
                        .Where(p => p.OwnerId == userId)
                        .Select(p => p.Id)
                        .ToListAsync();

                    model.TotalProperties = ownedProperties.Count;
                    model.OccupiedUnits = await _context.Units.CountAsync(u => ownedProperties.Contains(u.PropertyId) && u.Status == UnitStatus.Occupied);
                    model.VacantUnits = await _context.Units.CountAsync(u => ownedProperties.Contains(u.PropertyId) && u.Status == UnitStatus.Vacant);
                    
                    model.MonthlyRevenue = await _context.Payments
                        .Where(p => ownedProperties.Contains(p.PropertyId ?? 0) && 
                                   p.Date.Month == currentMonth && 
                                   p.Date.Year == currentYear)
                        .SumAsync(p => p.Amount);
                    
                    model.CompanyExpenses = await _context.Expenses
                        .Where(e => ownedProperties.Contains(e.PropertyId) && 
                                   e.RecordedDate.Month == currentMonth && 
                                   e.RecordedDate.Year == currentYear)
                        .SumAsync(e => e.Amount);
                    
                    model.NetCompanyProfit = model.MonthlyRevenue - model.CompanyExpenses;
                    break;

                case UserRole.Tenant:
                    // Tenant logic
                    var tenantAgreement = await _context.RentAgreements
                        .FirstOrDefaultAsync(ra => ra.TenantId == userId && ra.Status == "Active");
                    
                    if (tenantAgreement != null)
                    {
                        // Not modeled: arrears and monthly rent on agreement
                        model.OutstandingArrears = 0m;
                        model.MonthlyRevenue = 0m;
                    }
                    break;

                // Add cases for other roles...
                default:
                    // Default logic
                    break;
            }

            return model;
        }

        public async Task<int> GetVacantUnitsCountAsync(string propertyOfficerId = null)
        {
            if (!string.IsNullOrEmpty(propertyOfficerId))
            {
                var assignedProperties = await _context.Properties
                    .Where(p => p.SiteAssignedId.ToString() == propertyOfficerId)
                    .Select(p => p.Id)
                    .ToListAsync();

                return await _context.Units.CountAsync(u => assignedProperties.Contains(u.PropertyId) && u.Status == UnitStatus.Vacant);
            }

            return await _context.Units.CountAsync(u => u.Status == UnitStatus.Vacant);
        }

        // FIXED: Use the correct UserRole type
        public async Task<int> GetPendingApprovalsCountAsync(string userId, UserRole role)
        {
            switch (role)
            {
                case UserRole.Manager:
                    return await _context.WorkOrders.CountAsync(wo => wo.Status == WorkOrderStatus.WaitingApproval && wo.Cost >= 100000 && wo.Cost <= 250000);
                
                case UserRole.Supervisor:
                    return await _context.WorkOrders.CountAsync(wo => wo.Status == WorkOrderStatus.WaitingApproval && wo.Cost < 100000);
                
                default:
                    return 0;
            }
        }
    }
}