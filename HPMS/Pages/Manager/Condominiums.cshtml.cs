using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Pages.Manager
{
    public class CondominiumsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public CondominiumsModel(ApplicationDbContext context) => _context = context;

        public List<Property> Condominiums { get; set; } = new();
        public decimal TotalServiceCharges { get; set; }
        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }

        public async Task OnGetAsync()
        {
            Condominiums = await _context.Properties
                .Include(p => p.Owner)
                .Include(p => p.Units)
                .Where(p => p.PropertyType == "Condominium")
                .ToListAsync();

            TotalUnits = Condominiums.Sum(c => c.Units.Count);
            OccupiedUnits = Condominiums.Sum(c => c.Units.Count(u => u.Status == UnitStatus.Occupied));
            
            TotalServiceCharges = await _context.CondominiumServiceCharges
                .Where(sc => sc.Month == DateTime.Now.Month && sc.Year == DateTime.Now.Year)
                .SumAsync(sc => sc.ExpectedCollection);
        }
    }
}
