using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Pages.Manager
{
    public class ProfitLossModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public ProfitLossModel(ApplicationDbContext context) => _context = context;

        public decimal TotalRevenue { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetProfit { get; set; }
        public decimal TotalCommissions { get; set; }

        public async Task OnGetAsync()
        {
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            // Revenue from management fees
            TotalRevenue = await _context.Payments
                .Where(p => p.Date.Month == currentMonth && p.Date.Year == currentYear && p.Status == "Verified")
                .SumAsync(p => p.Amount * 0.05m); // Assuming 5% management fee

            // Company expenses
            TotalExpenses = await _context.Expenses
                .Where(e => e.ExpenseType == ExpenseType.CompanySide && 
                           e.Status == ExpenseStatus.Approved &&
                           e.RecordedDate.Month == currentMonth && 
                           e.RecordedDate.Year == currentYear)
                .SumAsync(e => e.Amount);

            // Commissions paid
            TotalCommissions = await _context.Commissions
                .Where(c => c.CommissionDate.Month == currentMonth && c.CommissionDate.Year == currentYear)
                .SumAsync(c => c.OfficerAmount);

            NetProfit = TotalRevenue - TotalExpenses - TotalCommissions;
        }
    }
}
