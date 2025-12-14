using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using HPMS;
using System.Security.Claims;

namespace HPMS.Pages.Supervisor
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) => _context = context;

        public int SupervisedOfficers { get; set; }
        public int TotalProperties { get; set; }
        public int PendingApprovals { get; set; }
        public int MaintenanceRequests { get; set; }
        public decimal TeamCommission { get; set; }

        public List<ApplicationUser> MyOfficers { get; set; } = new List<ApplicationUser>();
        public List<WorkOrder> PendingWorkOrders { get; set; } = new List<WorkOrder>();
        public List<Expense> PendingExpenses { get; set; } = new List<Expense>();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            // Get supervised property officers
            MyOfficers = await _context.Users
                .Where(u => u.SupervisorId == userId && u.Role == HPMS.Areas.Identity.Data.UserRole.PropertyOfficer)
                .ToListAsync();

            SupervisedOfficers = MyOfficers.Count;

            // Get officer IDs for property filtering
            var officerIds = MyOfficers.Select(o => o.Id).ToList();

            // Get properties managed by supervised officers
            var supervisedProperties = await _context.Properties
                .Where(p => p.SiteAssignedId.HasValue && officerIds.Contains(p.SiteAssignedId.Value.ToString()))
                .ToListAsync();

            TotalProperties = supervisedProperties.Count;

            // Pending approvals for supervisor (< 100,000 threshold)
            var propertyIds = supervisedProperties.Select(p => p.Id).ToList();
            
            PendingApprovals = propertyIds.Any() 
                ? await _context.WorkOrders
                    .CountAsync(wo => propertyIds.Contains(wo.PropertyId) && 
                                    wo.Status == WorkOrderStatus.WaitingApproval && 
                                    wo.Cost < 100000)
                : 0;

            MaintenanceRequests = propertyIds.Any()
                ? await _context.WorkOrders
                    .CountAsync(wo => propertyIds.Contains(wo.PropertyId) && wo.Status == WorkOrderStatus.Pending)
                : 0;

            // Calculate team commission from payments this month
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;
            
            var teamCommissions = propertyIds.Any()
                ? await _context.Commissions
                    .Where(c => c.SupervisorId == userId && 
                               c.CommissionDate.Month == currentMonth && 
                               c.CommissionDate.Year == currentYear)
                    .SumAsync(c => c.OfficerAmount)
                : 0m;

            // If no commission records, calculate based on property fee rates (5% of monthly revenue)
            if (teamCommissions == 0 && propertyIds.Any())
            {
                var monthlyRevenue = await _context.Payments
                    .Where(p => propertyIds.Contains(p.PropertyId ?? 0) &&
                               p.Date.Month == currentMonth &&
                               p.Date.Year == currentYear &&
                               p.Status == "Verified")
                    .SumAsync(p => p.Amount);
                
                TeamCommission = monthlyRevenue * 0.05m; // 5% of revenue as team commission
            }
            else
            {
                TeamCommission = teamCommissions;
            }

            // Load detailed lists
            PendingWorkOrders = propertyIds.Any()
                ? await _context.WorkOrders
                    .Include(wo => wo.Property)
                    .Include(wo => wo.Technician)
                    .Where(wo => propertyIds.Contains(wo.PropertyId) && 
                                wo.Status == WorkOrderStatus.WaitingApproval && 
                                wo.Cost < 100000)
                    .OrderByDescending(wo => wo.CreatedDate)
                    .Take(5)
                    .ToListAsync()
                : new List<WorkOrder>();

            PendingExpenses = propertyIds.Any()
                ? await _context.Expenses
                    .Include(e => e.Property)
                    .Include(e => e.RecordedBy)
                    .Where(e => propertyIds.Contains(e.PropertyId) && e.Status == ExpenseStatus.Pending)
                    .OrderByDescending(e => e.RecordedDate)
                    .Take(5)
                    .ToListAsync()
                : new List<Expense>();
        }
    }
}