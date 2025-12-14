using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HPMS.Pages.Owner
{
    public class MaintenanceModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public MaintenanceModel(ApplicationDbContext context) => _context = context;

        public List<WorkOrder> Requests { get; set; } = new();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return;

            var propertyIds = await _context.Properties
                .Where(p => p.OwnerId == userId)
                .Select(p => p.Id)
                .ToListAsync();

            Requests = await _context.WorkOrders
                .Include(w => w.Property)
                .Include(w => w.Tenant)
                .Include(w => w.Technician)
                .Where(w => propertyIds.Contains(w.PropertyId))
                .OrderByDescending(w => w.CreatedDate)
                .Take(50)
                .ToListAsync();
        }
    }
}
