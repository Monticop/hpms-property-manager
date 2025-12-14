using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using System.Security.Claims;
using HPMS;

namespace HPMS.Pages.Property_Officer
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) => _context = context;

        public int AssignedProperties { get; set; }
        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }
        public int VacantUnits { get; set; }
        public int PendingMaintenance { get; set; }
        public int RentCollections { get; set; }
        public decimal MonthlyCommission { get; set; }
        public int TenantComplaints { get; set; }
        public decimal TotalRentCollected { get; set; }
        public int OverdueRentals { get; set; }

        public List<Property> MyProperties { get; set; } = new List<Property>();
        public List<WorkOrder> RecentWorkOrders { get; set; } = new List<WorkOrder>();
        public List<Payment> RecentPayments { get; set; } = new List<Payment>();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            try
            {
                // Get assigned properties
                MyProperties = await _context.Properties
                    .Where(p => p.SiteAssignedId.ToString() == userId)
                    .Include(p => p.Units)
                    .Include(p => p.Owner)
                    .Include(p => p.Expenses)
                    .ToListAsync();

                AssignedProperties = MyProperties.Count;

                // Unit statistics using enum values
                var allUnits = MyProperties.SelectMany(p => p.Units).ToList();
                TotalUnits = allUnits.Count;
                OccupiedUnits = allUnits.Count(u => u.Status == UnitStatus.Occupied);
                VacantUnits = allUnits.Count(u => u.Status == UnitStatus.Vacant);

                // Get property IDs for queries
                var propertyIds = MyProperties.Select(p => p.Id).ToList();

                // Maintenance requests - only Pending status, exclude complaints
                PendingMaintenance = await _context.WorkOrders
                    .CountAsync(wo => propertyIds.Contains(wo.PropertyId) && 
                                    wo.Status == WorkOrderStatus.Pending &&
                                    wo.Type != "Complaint");

                // Rent collections - actual payments this month
                var currentMonth = DateTime.Now.Month;
                var currentYear = DateTime.Now.Year;
                
                RentCollections = await _context.Payments
                    .CountAsync(p => propertyIds.Contains(p.PropertyId ?? 0) && 
                                   p.Date.Month == currentMonth && 
                                   p.Date.Year == currentYear &&
                                   p.PaymentType == "Rent");

                // Total rent collected this month
                TotalRentCollected = await _context.Payments
                    .Where(p => propertyIds.Contains(p.PropertyId ?? 0) && 
                               p.Date.Month == currentMonth && 
                               p.Date.Year == currentYear &&
                               p.PaymentType == "Rent")
                    .SumAsync(p => p.Amount);

                // Overdue rentals - units that are occupied but haven't paid this month
                var occupiedUnitIds = allUnits
                    .Where(u => u.Status == UnitStatus.Occupied)
                    .Select(u => u.Id)
                    .ToList();

                var paidUnitsThisMonth = await _context.Payments
                    .Where(p => occupiedUnitIds.Contains(p.UnitId ?? 0) && 
                               p.Date.Month == currentMonth && 
                               p.Date.Year == currentYear &&
                               p.PaymentType == "Rent")
                    .Select(p => p.UnitId)
                    .Distinct()
                    .ToListAsync();

                // Overdue rentals - check RentAgreement end dates
                var unitsWithExpiredAgreements = await _context.RentAgreements
                    .Where(ra => occupiedUnitIds.Contains(ra.UnitId) && 
                                ra.EndDate < DateTime.Now &&
                                ra.Status != "Terminated")
                    .Select(ra => ra.UnitId)
                    .Distinct()
                    .ToListAsync();
                
                OverdueRentals = unitsWithExpiredAgreements.Count;

                // Commission calculation (10% of management fees from assigned properties)
                var totalManagementFees = MyProperties.Sum(p => 
                {
                    var propertyRent = p.Units.Where(u => u.Status == UnitStatus.Occupied).Sum(u => u.Rent);
                    return propertyRent * (p.FeeRate / 100m);
                });
                
                MonthlyCommission = totalManagementFees * 0.10m; // 10% for Property Officer

                // Tenant complaints - specifically marked as Complaint type, not completed
                TenantComplaints = await _context.WorkOrders
                    .CountAsync(wo => propertyIds.Contains(wo.PropertyId) && 
                                    wo.Type == "Complaint" &&
                                    wo.Status != WorkOrderStatus.Completed);

                // Recent work orders
                RecentWorkOrders = await _context.WorkOrders
                    .Include(wo => wo.Property)
                    .Include(wo => wo.Tenant)
                    .Where(wo => propertyIds.Contains(wo.PropertyId))
                    .OrderByDescending(wo => wo.CreatedDate)
                    .Take(5)
                    .ToListAsync();

                // Recent payments
                RecentPayments = await _context.Payments
                    .Include(p => p.Property)
                    .Include(p => p.Unit)
                    .Where(p => propertyIds.Contains(p.PropertyId ?? 0))
                    .OrderByDescending(p => p.Date)
                    .Take(5)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading property officer dashboard: {ex.Message}");
                // Set zeros instead of demo data for production
                AssignedProperties = 0;
                TotalUnits = 0;
                OccupiedUnits = 0;
                VacantUnits = 0;
                PendingMaintenance = 0;
                RentCollections = 0;
                MonthlyCommission = 0;
                TenantComplaints = 0;
                TotalRentCollected = 0;
                OverdueRentals = 0;
            }
        }
    }
}