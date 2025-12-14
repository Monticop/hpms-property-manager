using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Pages.Manager
{
    public class ExpensesModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public ExpensesModel(ApplicationDbContext context) => _context = context;

        public List<Expense> CompanyExpenses { get; set; } = new();
        public decimal TotalExpenses { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal ApprovedAmount { get; set; }

        public async Task OnGetAsync()
        {
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            CompanyExpenses = await _context.Expenses
                .Include(e => e.Property)
                .Include(e => e.RecordedBy)
                .Where(e => e.ExpenseType == ExpenseType.CompanySide)
                .OrderByDescending(e => e.RecordedDate)
                .Take(100)
                .ToListAsync();

            TotalExpenses = CompanyExpenses.Sum(e => e.Amount);
            PendingAmount = CompanyExpenses.Where(e => e.Status == ExpenseStatus.Pending).Sum(e => e.Amount);
            ApprovedAmount = CompanyExpenses.Where(e => e.Status == ExpenseStatus.Approved).Sum(e => e.Amount);
        }
    }
}
