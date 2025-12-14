using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HPMS.Pages.Owner
{
    public class ExpensesModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public ExpensesModel(ApplicationDbContext context) => _context = context;

        public List<Expense> Expenses { get; set; } = new();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return;

            var propertyIds = await _context.Properties
                .Where(p => p.OwnerId == userId)
                .Select(p => p.Id)
                .ToListAsync();

            Expenses = await _context.Expenses
                .Include(e => e.Property)
                .Where(e => propertyIds.Contains(e.PropertyId))
                .OrderByDescending(e => e.RecordedDate)
                .Take(50)
                .ToListAsync();
        }
    }
}
