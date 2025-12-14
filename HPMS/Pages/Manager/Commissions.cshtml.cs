using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Pages.Manager
{
    public class CommissionsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public CommissionsModel(ApplicationDbContext context) => _context = context;

        public List<Commission> Commissions { get; set; } = new();
        public decimal TotalCommissions { get; set; }

        public async Task OnGetAsync()
        {
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            Commissions = await _context.Commissions
                .Include(c => c.Officer)
                .Include(c => c.Payment)
                    .ThenInclude(p => p.Property)
                .Where(c => c.CommissionDate.Month == currentMonth && c.CommissionDate.Year == currentYear)
                .OrderByDescending(c => c.CommissionDate)
                .ToListAsync();

            TotalCommissions = Commissions.Sum(c => c.OfficerAmount);
        }
    }
}
