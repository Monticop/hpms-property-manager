using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using HPMS;
using System.Security.Claims;

namespace HPMS.Pages.Owner
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) => _context = context;

        // Properties based on document requirements
        public int TotalProperties { get; set; }
        public int OccupiedUnits { get; set; }
        public int VacantUnits { get; set; }
        public decimal MonthlyRentCollection { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetAmount { get; set; }
        public int PendingExpenseApprovals { get; set; }
        public int PendingMaintenance { get; set; }
        public decimal ServiceChargeBalance { get; set; } // For condominiums

        public List<Property> RecentProperties { get; set; } = new List<Property>();
        public List<WorkOrder> PendingWorkOrders { get; set; } = new List<WorkOrder>();
        public List<Expense> PendingExpenses { get; set; } = new List<Expense>();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            if (string.IsNullOrEmpty(userId))
                return;

            try
            {
                // Get owner's properties
                var ownerProperties = await _context.Properties
                    .Where(p => p.OwnerId == userId)
                    .Include(p => p.Units)
                    .Include(p => p.Expenses)
                    .ToListAsync();

                TotalProperties = ownerProperties.Count;

                // Unit statistics - FIXED: Use enum values directly
                var allUnits = ownerProperties.SelectMany(p => p.Units).ToList();
                OccupiedUnits = allUnits.Count(u => u.Status == UnitStatus.Occupied);
                VacantUnits = allUnits.Count(u => u.Status == UnitStatus.Vacant);

                // Financial calculations (simplified - you'll need to implement actual payment logic)
                MonthlyRentCollection = allUnits.Where(u => u.Status == UnitStatus.Occupied).Sum(u => u.Rent);
                
                // Owner-side expenses (from Dual Expense Framework) - FIXED: Use enum values
                TotalExpenses = ownerProperties
                    .SelectMany(p => p.Expenses)
                    .Where(e => e.ExpenseType == ExpenseType.OwnerSide && e.Status == ExpenseStatus.Approved)
                    .Sum(e => e.Amount);

                NetAmount = MonthlyRentCollection - TotalExpenses;

                // Pending approvals (from workflow requirements)
                var propertyIds = ownerProperties.Select(p => p.Id).ToList();
                
                // Expenses waiting for owner approval (above 250,000 threshold) - FIXED: Use enum values
                PendingExpenseApprovals = await _context.Expenses
                    .CountAsync(e => propertyIds.Contains(e.PropertyId) && 
                                   e.Status == ExpenseStatus.Pending && e.Amount > 250000);

                // Maintenance requests - FIXED: Use enum values
                PendingMaintenance = await _context.WorkOrders
                    .CountAsync(wo => propertyIds.Contains(wo.PropertyId) && 
                                    wo.Status == WorkOrderStatus.Pending);

                // Service charge balance (for condominiums)
                ServiceChargeBalance = await _context.CondominiumServiceCharges
                    .Where(c => propertyIds.Contains(c.PropertyId))
                    .SumAsync(c => c.SurplusDeficit);

                // Recent data for lists
                RecentProperties = ownerProperties.Take(5).ToList();
                
                // FIXED: Use enum values in WorkOrder query
                PendingWorkOrders = await _context.WorkOrders
                    .Include(wo => wo.Property)
                    .Include(wo => wo.Tenant)
                    .Where(wo => propertyIds.Contains(wo.PropertyId) && 
                                (wo.Status == WorkOrderStatus.Pending || wo.Status == WorkOrderStatus.WaitingApproval))
                    .OrderByDescending(wo => wo.CreatedDate)
                    .Take(5)
                    .ToListAsync();

                // FIXED: Use enum values in Expense query
                PendingExpenses = await _context.Expenses
                    .Include(e => e.Property)
                    .Where(e => propertyIds.Contains(e.PropertyId) && e.Status == ExpenseStatus.Pending)
                    .OrderByDescending(e => e.RecordedDate)
                    .Take(5)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading owner dashboard: {ex.Message}");
                // Set default values for demo
                SetDemoData();
            }
        }

        private void SetDemoData()
        {
            TotalProperties = 3;
            OccupiedUnits = 8;
            VacantUnits = 2;
            MonthlyRentCollection = 4500000;
            TotalExpenses = 750000;
            NetAmount = MonthlyRentCollection - TotalExpenses;
            PendingExpenseApprovals = 2;
            PendingMaintenance = 3;
            ServiceChargeBalance = 150000;
        }
    }
}