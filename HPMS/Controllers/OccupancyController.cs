using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HPMS.Areas.Identity.Data;
using HPMS.Models;
using HPMS.Services;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Controllers
{
    [Authorize]
    public class OccupancyController : Controller
    {
        private readonly IOccupancyService _occupancyService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public OccupancyController(
            IOccupancyService occupancyService,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _occupancyService = occupancyService;
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index(OccupancyFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var occupancyData = await _occupancyService.GetOccupancyDataAsync(filter, user.Id, user.Role);

            // Populate dropdown lists for filters
            await PopulateFilterDropdowns(user);

            ViewBag.Filter = filter;
            return View(occupancyData);
        }

        [HttpGet]
        public async Task<IActionResult> PropertyDetails(int propertyId, OccupancyFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            filter.PropertyId = propertyId;
            var occupancyData = await _occupancyService.GetOccupancyDataAsync(filter, user.Id, user.Role);

            var property = await _context.Properties
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == propertyId);

            ViewBag.Property = property;
            ViewBag.Filter = filter;

            return View("PropertyOccupancy", occupancyData);
        }

        [HttpPost]
        public async Task<IActionResult> ExportToExcel(OccupancyFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var occupancyData = await _occupancyService.GetOccupancyDataAsync(filter, user.Id, user.Role);

            // TODO: Implement Excel export using a library like EPPlus or ClosedXML
            // For now, return a simple CSV

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Unit Code,Property,District,Rent,Status,Tenant,Occupied Since");

            foreach (var unit in occupancyData.UnitDetails)
            {
                csv.AppendLine($"{unit.UnitCode},{unit.PropertyName},{unit.District},{unit.Rent},{unit.Status},{unit.TenantName},{unit.OccupiedSince?.ToString("yyyy-MM-dd")}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"Occupancy_Report_{DateTime.Now:yyyyMMdd}.csv");
        }

        private async Task PopulateFilterDropdowns(ApplicationUser user)
        {
            var propertiesQuery = _context.Properties.AsQueryable();

            // Role-based filtering
            propertiesQuery = user.Role switch
            {
                Areas.Identity.Data.UserRole.PropertyOfficer => propertiesQuery.Where(p => p.SiteAssignedId.ToString() == user.Id),
                Areas.Identity.Data.UserRole.Supervisor => propertiesQuery.Where(p => p.SiteAssigned != null && p.SiteAssigned.SupervisorId == user.Id),
                Areas.Identity.Data.UserRole.Owner => propertiesQuery.Where(p => p.OwnerId == user.Id),
                _ => propertiesQuery
            };

            var properties = await propertiesQuery.ToListAsync();

            ViewBag.Properties = new SelectList(properties, "Id", "Name");
            ViewBag.Districts = new SelectList(properties.Select(p => p.District).Distinct().OrderBy(d => d));
            ViewBag.Regions = new SelectList(properties.Select(p => p.Region).Distinct().OrderBy(r => r));
            ViewBag.Years = new SelectList(Enumerable.Range(DateTime.Now.Year - 5, 10).Reverse());
            ViewBag.Months = new SelectList(new[]
            {
                new { Value = 1, Text = "January" },
                new { Value = 2, Text = "February" },
                new { Value = 3, Text = "March" },
                new { Value = 4, Text = "April" },
                new { Value = 5, Text = "May" },
                new { Value = 6, Text = "June" },
                new { Value = 7, Text = "July" },
                new { Value = 8, Text = "August" },
                new { Value = 9, Text = "September" },
                new { Value = 10, Text = "October" },
                new { Value = 11, Text = "November" },
                new { Value = 12, Text = "December" }
            }, "Value", "Text");
            ViewBag.UnitStatuses = new SelectList(new[] { "Occupied", "Vacant", "Maintenance" });
        }
    }
}
