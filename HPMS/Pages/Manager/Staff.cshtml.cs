using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS;

namespace HPMS.Pages.Manager
{
    public class StaffModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public StaffModel(ApplicationDbContext context) => _context = context;

        public List<ApplicationUser> StaffMembers { get; set; } = new();

        public async Task OnGetAsync()
        {
            StaffMembers = await _context.Users
                .Where(u => u.Role == HPMS.Areas.Identity.Data.UserRole.PropertyOfficer || 
                           u.Role == HPMS.Areas.Identity.Data.UserRole.Supervisor || 
                           u.Role == HPMS.Areas.Identity.Data.UserRole.Technician)
                .OrderBy(u => u.Name)
                .ToListAsync();
        }
    }
}
