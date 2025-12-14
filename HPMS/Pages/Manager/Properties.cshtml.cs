using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Pages.Manager
{
    public class PropertiesModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public PropertiesModel(ApplicationDbContext context) => _context = context;

        public List<Property> Properties { get; set; } = new();

        public async Task OnGetAsync()
        {
            Properties = await _context.Properties
                .Include(p => p.Units)
                .Include(p => p.Owner)
                .OrderBy(p => p.Name)
                .ToListAsync();
        }
    }
}
