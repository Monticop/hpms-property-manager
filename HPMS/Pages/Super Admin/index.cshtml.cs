using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using HPMS;

namespace HPMS.Pages.SuperAdmin
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) => _context = context;

        public int TotalUsers { get; set; }
        public int TotalProperties { get; set; }
        public int ActiveTenants { get; set; }
        public decimal SystemRevenue { get; set; }
        public int PendingApprovals { get; set; }
        public int SystemHealth { get; set; }

        public List<ApplicationUser> RecentUsers { get; set; } = new List<ApplicationUser>();
        public List<Property> RecentProperties { get; set; } = new List<Property>();
        public List<WorkOrder> CriticalIssues { get; set; } = new List<WorkOrder>();

        public async Task OnGetAsync()
        {
            try
            {
                // System-wide statistics
                TotalUsers = await _context.Users.CountAsync();
                TotalProperties = await _context.Properties.CountAsync();
                ActiveTenants = await _context.Units.CountAsync(u => u.Status == UnitStatus.Occupied);

                // Financial overview
                SystemRevenue = await _context.Properties.SumAsync(p => p.FeeRate);

                // All pending approvals across the system
                PendingApprovals = await _context.WorkOrders
                    .CountAsync(wo => wo.Status == WorkOrderStatus.WaitingApproval);

                // System health (simplified)
                SystemHealth = 95; // Would be calculated based on various metrics

                // Recent activity
                RecentUsers = await _context.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(5)
                    .ToListAsync();

                RecentProperties = await _context.Properties
                    .Include(p => p.Owner)
                    .OrderByDescending(p => p.Id)
                    .Take(5)
                    .ToListAsync();

                CriticalIssues = await _context.WorkOrders
                    .Include(wo => wo.Property)
                    .Include(wo => wo.Technician)
                    .Where(wo => wo.Type == "Emergency" || wo.Cost > 500000)
                    .OrderByDescending(wo => wo.CreatedDate)
                    .Take(5)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading super admin dashboard: {ex.Message}");
                // Demo data
                TotalUsers = 45;
                TotalProperties = 28;
                ActiveTenants = 120;
                SystemRevenue = 25000000;
                PendingApprovals = 8;
                SystemHealth = 95;
            }
        }
    }
}