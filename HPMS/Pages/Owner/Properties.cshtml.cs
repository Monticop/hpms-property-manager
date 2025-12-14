using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HPMS.Pages.Owner
{
    public class PropertiesModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public PropertiesModel(ApplicationDbContext context) => _context = context;

        public List<Property> Properties { get; set; } = new();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return;

            Properties = await _context.Properties
                .Where(p => p.OwnerId == userId)
                .Include(p => p.Units)
                .OrderBy(p => p.Name)
                .ToListAsync();
        }
    }
}
