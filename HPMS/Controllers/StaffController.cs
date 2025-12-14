using HPMS.Areas.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Controllers
{
    [Authorize(Roles = "Supervisor,Manager,SuperAdmin")]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StaffController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Officers()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            List<ApplicationUser> officers = new List<ApplicationUser>();

            if (user.Role == Areas.Identity.Data.UserRole.Supervisor)
            {
                // Show only officers supervised by this supervisor
                officers = await _context.Users
                    .Where(u => u.SupervisorId == user.Id && u.Role == Areas.Identity.Data.UserRole.PropertyOfficer)
                    .ToListAsync();
            }
            else if (user.Role == Areas.Identity.Data.UserRole.Manager || user.Role == Areas.Identity.Data.UserRole.SuperAdmin)
            {
                // Show all property officers
                officers = await _context.Users
                    .Where(u => u.Role == Areas.Identity.Data.UserRole.PropertyOfficer)
                    .ToListAsync();
            }

            // Get performance data for each officer
            var officerPerformance = new Dictionary<string, object>();
            
            foreach (var officer in officers)
            {
                var propertyIds = await _context.Properties
                    .Where(p => p.SiteAssignedId.ToString() == officer.Id)
                    .Select(p => p.Id)
                    .ToListAsync();

                var propertiesCount = propertyIds.Count;
                var currentMonth = DateTime.Now.Month;
                var currentYear = DateTime.Now.Year;

                var monthlyPayments = propertyIds.Any()
                    ? await _context.Payments
                        .Where(p => propertyIds.Contains(p.PropertyId ?? 0) &&
                                   p.Date.Month == currentMonth &&
                                   p.Date.Year == currentYear &&
                                   p.Status == "Verified")
                        .SumAsync(p => p.Amount)
                    : 0m;

                var pendingMaintenance = propertyIds.Any()
                    ? await _context.WorkOrders
                        .CountAsync(wo => propertyIds.Contains(wo.PropertyId) && 
                                         wo.Status == WorkOrderStatus.Pending)
                    : 0;

                var monthlyCommission = await _context.Commissions
                    .Where(c => c.OfficerId == officer.Id &&
                               c.CommissionDate.Month == currentMonth &&
                               c.CommissionDate.Year == currentYear)
                    .SumAsync(c => c.OfficerAmount);

                officerPerformance[officer.Id] = new
                {
                    Properties = propertiesCount,
                    MonthlyRevenue = monthlyPayments,
                    PendingMaintenance = pendingMaintenance,
                    Commission = monthlyCommission
                };
            }

            ViewBag.Officers = officers;
            ViewBag.Performance = officerPerformance;
            ViewBag.UserRole = user.Role;

            return View();
        }

        public async Task<IActionResult> Performance(string id)
        {
            var officer = await _context.Users.FindAsync(id);
            if (officer == null || officer.Role != Areas.Identity.Data.UserRole.PropertyOfficer)
                return NotFound();

            var user = await _userManager.GetUserAsync(User);
            
            // Check authorization: supervisor can only view their officers
            if (user.Role == Areas.Identity.Data.UserRole.Supervisor && officer.SupervisorId != user.Id)
                return Forbid();

            var propertyIds = await _context.Properties
                .Where(p => p.SiteAssignedId.ToString() == officer.Id)
                .Select(p => p.Id)
                .ToListAsync();

            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            // Get 6 months performance data
            var monthlyData = new List<object>();
            for (int i = 5; i >= 0; i--)
            {
                var targetDate = DateTime.Now.AddMonths(-i);
                var month = targetDate.Month;
                var year = targetDate.Year;

                var revenue = propertyIds.Any()
                    ? await _context.Payments
                        .Where(p => propertyIds.Contains(p.PropertyId ?? 0) &&
                                   p.Date.Month == month &&
                                   p.Date.Year == year &&
                                   p.Status == "Verified")
                        .SumAsync(p => p.Amount)
                    : 0m;

                var commission = await _context.Commissions
                    .Where(c => c.OfficerId == officer.Id &&
                               c.CommissionDate.Month == month &&
                               c.CommissionDate.Year == year)
                    .SumAsync(c => c.OfficerAmount);

                monthlyData.Add(new
                {
                    Month = targetDate.ToString("MMM yyyy"),
                    Revenue = revenue,
                    Commission = commission
                });
            }

            var properties = await _context.Properties
                .Where(p => p.SiteAssignedId.ToString() == officer.Id)
                .Include(p => p.Units)
                .ToListAsync();

            ViewBag.Officer = officer;
            ViewBag.Properties = properties;
            ViewBag.MonthlyData = monthlyData;
            ViewBag.TotalProperties = properties.Count;
            ViewBag.OccupiedUnits = properties.Sum(p => p.Units.Count(u => u.Status == UnitStatus.Occupied));
            ViewBag.VacantUnits = properties.Sum(p => p.Units.Count(u => u.Status == UnitStatus.Vacant));

            return View();
        }
    }
}
