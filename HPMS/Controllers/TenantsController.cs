using HPMS.Models;
using HPMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using HPMS.Areas.Identity.Data;
using System.Text;

namespace HPMS.Controllers
{
    [Authorize]
    public class TenantsController : Controller
    {
        private readonly ITenantService _tenantService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public TenantsController(ITenantService tenantService, UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _tenantService = tenantService;
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index(TenantFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var userRole = user.Role;
            var userId = user.Id;

            var viewModel = await _tenantService.GetTenantsAsync(filter, userRole, userId);
            await PopulateFilterDropdowns(filter, userRole, userId);

            ViewBag.CurrentFilter = filter;
            return View(viewModel);
        }

        public async Task<IActionResult> ExportToExcel(TenantFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var viewModel = await _tenantService.GetTenantsAsync(filter, user.Role, user.Id);

            var csv = new StringBuilder();
            csv.AppendLine("Tenant Name,Email,Phone,Property,Unit,Rent Amount,Lease Start,Lease End,Status,Total Paid,Outstanding Balance");

            foreach (var tenant in viewModel.Tenants)
            {
                csv.AppendLine($"{tenant.TenantName},{tenant.Email},{tenant.Phone},{tenant.PropertyName},{tenant.UnitCode},{tenant.RentAmount:F2},{tenant.LeaseStart?.ToString("yyyy-MM-dd")},{tenant.LeaseEnd?.ToString("yyyy-MM-dd")},{tenant.Status},{tenant.TotalPaid:F2},{tenant.OutstandingBalance:F2}");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"Tenants_{DateTime.Now:yyyyMMdd}.csv");
        }

        private async Task PopulateFilterDropdowns(TenantFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            // Properties
            var properties = await _tenantService.GetPropertiesForUserAsync(userRole, userId);
            ViewBag.Properties = properties;

            // Districts and Regions
            switch (userRole)
            {
                case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                    ViewBag.Districts = _context.Properties.Select(p => p.District).Distinct().ToList();
                    ViewBag.Regions = _context.Properties.Select(p => p.Region).Distinct().ToList();
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Owner:
                case HPMS.Areas.Identity.Data.UserRole.Manager:
                    ViewBag.Districts = _context.Properties.Where(p => p.OwnerId == userId).Select(p => p.District).Distinct().ToList();
                    ViewBag.Regions = _context.Properties.Where(p => p.OwnerId == userId).Select(p => p.Region).Distinct().ToList();
                    break;
                default:
                    ViewBag.Districts = new List<string>();
                    ViewBag.Regions = new List<string>();
                    break;
            }

            // Statuses
            ViewBag.Statuses = new List<string> { "Active", "Expired", "Terminated", "Pending" };
        }
    }
}
