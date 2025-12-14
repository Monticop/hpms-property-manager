using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using HPMS;
using System.Security.Claims;

namespace HPMS.Pages.Manager
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) => _context = context;

        // Manager Overview Statistics
        public int TotalProperties { get; set; }
        public int TotalStaff { get; set; }
        public int PendingManagerApprovals { get; set; }
        public int PendingMaintenance { get; set; }
        public decimal TotalMonthlyRevenue { get; set; }
        public decimal CompanyExpenses { get; set; }
        public decimal NetCompanyProfit { get; set; }
        public int OverdueRentals { get; set; }

        // Lists for detailed views
        public List<WorkOrder> PendingWorkOrders { get; set; } = new List<WorkOrder>();
        public List<Expense> PendingExpenses { get; set; } = new List<Expense>();
        public List<Report> PendingReports { get; set; } = new List<Report>();
        public List<Property> LowOccupancyProperties { get; set; } = new List<Property>();

        public async Task OnGetAsync()
        {
            // Total Properties
            TotalProperties = await _context.Properties.CountAsync();

            // Total Staff (Property Officers, Supervisors, Technicians)
            TotalStaff = await _context.Users
                .CountAsync(u => u.Role == HPMS.Areas.Identity.Data.UserRole.PropertyOfficer || 
                   u.Role == HPMS.Areas.Identity.Data.UserRole.Supervisor || 
                   u.Role == HPMS.Areas.Identity.Data.UserRole.Technician);

            // Pending Approvals for Manager (100,000–250,000 range)
            PendingManagerApprovals = await _context.WorkOrders
                .CountAsync(wo => (wo.Status == WorkOrderStatus.WaitingApproval) &&
                                wo.Cost >= 100000 && wo.Cost <= 250000);

            // Pending Maintenance (all statuses)
            PendingMaintenance = await _context.WorkOrders
                .CountAsync(wo => wo.Status == WorkOrderStatus.Pending);

            // Financial Calculations
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            // Total Revenue (Management fees from all properties)
            TotalMonthlyRevenue = await _context.Properties.SumAsync(p => p.FeeRate);

            // Company-side Expenses (from Dual Expense Framework)
            CompanyExpenses = await _context.Expenses
                .Where(e => e.ExpenseType == ExpenseType.CompanySide && 
                           e.Status == ExpenseStatus.Approved &&
                           e.RecordedDate.Month == currentMonth &&
                           e.RecordedDate.Year == currentYear)
                .SumAsync(e => e.Amount);

            NetCompanyProfit = TotalMonthlyRevenue - CompanyExpenses;

            // Overdue Rentals (simplified - units with no recent payments)
            OverdueRentals = await _context.Units
                .CountAsync(u => u.Status == UnitStatus.Occupied); // This would need actual payment tracking

            // Load detailed lists
            await LoadPendingWorkOrders();
            await LoadPendingExpenses();
            await LoadPendingReports();
            await LoadLowOccupancyProperties();
        }

        private async Task LoadPendingWorkOrders()
        {
            PendingWorkOrders = await _context.WorkOrders
                .Include(wo => wo.Property)
                .Include(wo => wo.Technician)
                .Where(wo => wo.Status == WorkOrderStatus.WaitingApproval &&
                            wo.Cost >= 100000 && wo.Cost <= 250000)
                .OrderByDescending(wo => wo.CreatedDate)
                .Take(5)
                .ToListAsync();
        }

        private async Task LoadPendingExpenses()
        {
            PendingExpenses = await _context.Expenses
                .Include(e => e.Property)
                .Include(e => e.RecordedBy)
                .Where(e => e.Status == ExpenseStatus.Pending && e.ExpenseType == ExpenseType.CompanySide)
                .OrderByDescending(e => e.RecordedDate)
                .Take(5)
                .ToListAsync();
        }

        private async Task LoadPendingReports()
        {
            PendingReports = await _context.Reports
                .Include(r => r.Property)
                .Where(r => r.Status == "PendingApproval" && !r.ManagerApproval)
                .OrderByDescending(r => r.GeneratedDate)
                .Take(5)
                .ToListAsync();
        }

        private async Task LoadLowOccupancyProperties()
        {
            var allProperties = await _context.Properties
                .Include(p => p.Units)
                .ToListAsync();

            LowOccupancyProperties = allProperties
                .Where(p => 
                {
                    var totalUnits = p.Units.Count;
                    var occupiedUnits = p.Units.Count(u => u.Status == UnitStatus.Occupied);
                    return totalUnits > 0 && (occupiedUnits * 100.0 / totalUnits) < 60; // Less than 60% occupancy
                })
                .Take(5)
                .ToList();
        }
    }
}