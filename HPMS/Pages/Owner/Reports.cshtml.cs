using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HPMS.Pages.Owner
{
    public class ReportsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public ReportsModel(ApplicationDbContext context) => _context = context;

        public decimal MonthlyRevenue { get; set; }
        public decimal MonthlyExpenses { get; set; }
        public decimal Net => MonthlyRevenue - MonthlyExpenses;
        public int PropertyCount { get; set; }
        public List<Payment> Payments { get; set; } = new();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return;

            var propertyIds = await _context.Properties
                .Where(p => p.OwnerId == userId)
                .Select(p => p.Id)
                .ToListAsync();

            PropertyCount = propertyIds.Count;
            var now = DateTime.Now;

            MonthlyRevenue = await _context.Payments
                .Where(p => propertyIds.Contains(p.PropertyId ?? 0) &&
                            p.Date.Month == now.Month &&
                            p.Date.Year == now.Year)
                .SumAsync(p => p.Amount);

            MonthlyExpenses = await _context.Expenses
                .Where(e => propertyIds.Contains(e.PropertyId) &&
                            e.RecordedDate.Month == now.Month &&
                            e.RecordedDate.Year == now.Year &&
                            e.ExpenseType == ExpenseType.OwnerSide)
                .SumAsync(e => e.Amount);

            Payments = await _context.Payments
                .Include(p => p.Property)
                .Include(p => p.Tenant)
                .Where(p => propertyIds.Contains(p.PropertyId ?? 0))
                .OrderByDescending(p => p.Date)
                .Take(25)
                .ToListAsync();
        }
    }
}
