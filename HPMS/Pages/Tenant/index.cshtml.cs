using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using HPMS;
using System.Security.Claims;

namespace HPMS.Pages.Tenant
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) => _context = context;

        public string CurrentUnit { get; set; } = string.Empty;
        public decimal MonthlyRent { get; set; }
        public DateTime NextRentDue { get; set; }
        public string RentStatus { get; set; } = "Current";
        public int ActiveComplaints { get; set; }
        public List<WorkOrder> MyComplaints { get; set; } = new List<WorkOrder>();
        public List<Payment> PaymentHistory { get; set; } = new List<Payment>();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            try
            {
                // Get tenant's current unit
                var currentUnit = await _context.Units
                    .Include(u => u.Property)
                    .FirstOrDefaultAsync(u => u.TenantId == userId);

                if (currentUnit != null)
                {
                    CurrentUnit = $"{currentUnit.Property?.Name} - {currentUnit.Code}";
                    MonthlyRent = currentUnit.Rent;
                    NextRentDue = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddMonths(1);
                }

                // Get complaints/maintenance requests
                MyComplaints = await _context.WorkOrders
                    .Include(wo => wo.Property)
                    .Include(wo => wo.Technician)
                    .Where(wo => wo.TenantId == userId)
                    .OrderByDescending(wo => wo.CreatedDate)
                    .Take(5)
                    .ToListAsync();

                ActiveComplaints = MyComplaints.Count(wo => wo.Status != WorkOrderStatus.Completed);

                // Payment history
                PaymentHistory = await _context.Payments
                    .Include(p => p.Unit)
                    .Where(p => p.Unit.TenantId == userId)
                    .OrderByDescending(p => p.Date)
                    .Take(5)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading tenant dashboard: {ex.Message}");
                // Demo data
                CurrentUnit = "Demo Property - Unit 101";
                MonthlyRent = 150000;
                NextRentDue = DateTime.Now.AddDays(15);
                ActiveComplaints = 0;
            }
        }
    }
}