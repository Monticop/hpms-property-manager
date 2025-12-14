using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using System.Security.Claims;
using HPMS;

namespace HPMS.Pages.Referrer
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) => _context = context;

        public int ReferredProperties { get; set; }
        public decimal TotalCommissions { get; set; }
        public decimal MonthlyCommissions { get; set; }
        public int ActiveProperties { get; set; }
        public decimal LifetimeEarnings { get; set; }
        public int TotalTenants { get; set; }

        public List<Property> MyReferrals { get; set; } = new List<Property>();
        public List<Commission> RecentCommissions { get; set; } = new List<Commission>();
        public List<Payment> RecentReferralPayments { get; set; } = new List<Payment>();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            try
            {
                // Get properties referred by this user
                // Assuming we add a ReferrerId field to Property model
                MyReferrals = await _context.Properties
                    .Where(p => p.ReferrerId == userId) // This needs to be added to Property model
                    .Include(p => p.Owner)
                    .Include(p => p.Units)
                    .Include(p => p.Payments)
                    .ToListAsync();

                ReferredProperties = MyReferrals.Count;

                // Count active properties (with occupied units)
                ActiveProperties = MyReferrals.Count(p => 
                    p.Units.Any(u => u.Status == UnitStatus.Occupied));

                // Total tenants in referred properties
                TotalTenants = MyReferrals
                    .SelectMany(p => p.Units)
                    .Count(u => u.Status == UnitStatus.Occupied);

                // Commission calculations (20% lifetime commission from management fees)
                var currentMonth = DateTime.Now.Month;
                var currentYear = DateTime.Now.Year;

                // Calculate commissions from payments this month
                var monthlyPayments = MyReferrals
                    .SelectMany(p => p.Payments)
                    .Where(p => p.Date.Month == currentMonth && p.Date.Year == currentYear)
                    .ToList();

                // Management fee for each payment = payment amount * property fee rate
                MonthlyCommissions = monthlyPayments.Sum(p => 
                {
                    var property = MyReferrals.FirstOrDefault(prop => prop.Id == p.PropertyId);
                    if (property != null)
                    {
                        var managementFee = p.Amount * (property.FeeRate / 100m);
                        return managementFee * 0.20m; // 20% commission
                    }
                    return 0;
                });

                // Total lifetime commissions (from all payments)
                var allPayments = MyReferrals
                    .SelectMany(p => p.Payments)
                    .ToList();

                TotalCommissions = allPayments.Sum(p => 
                {
                    var property = MyReferrals.FirstOrDefault(prop => prop.Id == p.PropertyId);
                    if (property != null)
                    {
                        var managementFee = p.Amount * (property.FeeRate / 100m);
                        return managementFee * 0.20m; // 20% commission
                    }
                    return 0;
                });

                LifetimeEarnings = TotalCommissions;

                // Load commission records from database
                RecentCommissions = await _context.Commissions
                    .Include(c => c.Payment)
                    .ThenInclude(p => p.Property)
                    .Where(c => c.ReferrerId == userId)
                    .OrderByDescending(c => c.CommissionDate)
                    .Take(5)
                    .ToListAsync();

                // Recent payments from referred properties
                RecentReferralPayments = await _context.Payments
                    .Include(p => p.Property)
                    .Include(p => p.Unit)
                    .Where(p => MyReferrals.Select(prop => prop.Id).Contains(p.PropertyId ?? 0))
                    .OrderByDescending(p => p.Date)
                    .Take(5)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading referrer dashboard: {ex.Message}");
                // Set zeros for production
                ReferredProperties = 0;
                TotalCommissions = 0;
                MonthlyCommissions = 0;
                ActiveProperties = 0;
                LifetimeEarnings = 0;
                TotalTenants = 0;
            }
        }
    }
}