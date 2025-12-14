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
    public class MaintenanceController : Controller
    {
        private readonly IMaintenanceService _maintenanceService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public MaintenanceController(IMaintenanceService maintenanceService, UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _maintenanceService = maintenanceService;
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index(MaintenanceFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var userRole = user.Role;
            var userId = user.Id;

            var viewModel = await _maintenanceService.GetMaintenanceDataAsync(filter, userRole, userId);
            await PopulateFilterDropdowns(filter, userRole, userId);

            ViewBag.CurrentFilter = filter;
            return View(viewModel);
        }

        public async Task<IActionResult> ExportToExcel(MaintenanceFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var viewModel = await _maintenanceService.GetMaintenanceDataAsync(filter, user.Role, user.Id);

            var csv = new StringBuilder();
            csv.AppendLine("Date,Property,Tenant,Description,Status,Priority,Assigned To,Completed Date,Cost");

            foreach (var request in viewModel.Requests)
            {
                csv.AppendLine($"{request.RequestDate:yyyy-MM-dd},{request.PropertyName},{request.TenantName},{request.Description},{request.Status},{request.Priority},{request.AssignedToName},{request.CompletedDate?.ToString("yyyy-MM-dd") ?? "N/A"},{request.Cost?.ToString("F2") ?? "N/A"}");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"Maintenance_{DateTime.Now:yyyyMMdd}.csv");
        }

        private async Task PopulateFilterDropdowns(MaintenanceFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            // Years
            var years = Enumerable.Range(DateTime.Now.Year - 5, 6).Reverse().ToList();
            ViewBag.Years = years;

            // Months
            ViewBag.Months = Enumerable.Range(1, 12)
                .Select(m => new { Value = m, Text = new DateTime(2000, m, 1).ToString("MMMM") })
                .ToList();

            // Properties
            var properties = await _maintenanceService.GetPropertiesForUserAsync(userRole, userId);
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
            ViewBag.Statuses = Enum.GetNames(typeof(WorkOrderStatus)).ToList();

            // Priorities (Work Order Types)
            ViewBag.Priorities = new List<string> { "Plumbing", "Electrical", "HVAC", "Carpentry", "Painting", "Cleaning", "General", "Emergency" };

            // Technicians
            var technicians = await _maintenanceService.GetTechniciansAsync();
            ViewBag.Technicians = technicians;
        }
    }
}
