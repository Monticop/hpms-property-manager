using HPMS.Models;
using HPMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using HPMS.Areas.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly IReportService _reportService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ReportsController(IReportService reportService, UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _reportService = reportService;
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index(ReportFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var userRole = user.Role;
            var userId = user.Id;

            ReportViewModel? viewModel = null;
            
            if (!string.IsNullOrEmpty(filter.ReportType))
            {
                viewModel = await _reportService.GenerateReportAsync(filter, userRole, userId);
                viewModel.GeneratedBy = user.Name;
            }

            await PopulateFilterDropdowns(filter, userRole, userId);
            
            ViewBag.CurrentFilter = filter;
            return View(viewModel);
        }

        public async Task<IActionResult> DownloadPdf(ReportFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var report = await _reportService.GenerateReportAsync(filter, user.Role, user.Id);
            report.GeneratedBy = user.Name;
            
            var pdfBytes = await _reportService.GeneratePdfReportAsync(report);
            
            return File(pdfBytes, "text/html", $"Report_{filter.ReportType}_{DateTime.Now:yyyyMMdd}.html");
        }

        private async Task PopulateFilterDropdowns(ReportFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            // Years
            var years = Enumerable.Range(DateTime.Now.Year - 5, 6).Reverse().ToList();
            ViewBag.Years = years;

            // Months
            ViewBag.Months = Enumerable.Range(1, 12)
                .Select(m => new { Value = m, Text = new DateTime(2000, m, 1).ToString("MMMM") })
                .ToList();

            // Properties
            var properties = await _reportService.GetPropertiesForUserAsync(userRole, userId);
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

            // Report Types
            ViewBag.ReportTypes = new List<string> { "Revenue", "Occupancy", "Payments", "Maintenance" };
        }

        [Authorize(Roles = "Supervisor,Manager,SuperAdmin")]
        public async Task<IActionResult> Team()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            List<ApplicationUser> officers = new List<ApplicationUser>();

            if (user.Role == HPMS.Areas.Identity.Data.UserRole.Supervisor)
            {
                officers = await _context.Users
                    .Where(u => u.SupervisorId == user.Id && u.Role == HPMS.Areas.Identity.Data.UserRole.PropertyOfficer)
                    .ToListAsync();
            }
            else
            {
                officers = await _context.Users
                    .Where(u => u.Role == HPMS.Areas.Identity.Data.UserRole.PropertyOfficer)
                    .ToListAsync();
            }

            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            // Calculate team metrics
            var teamMetrics = new List<object>();
            decimal totalRevenue = 0;
            decimal totalCommission = 0;
            int totalProperties = 0;

            foreach (var officer in officers)
            {
                var propertyIds = await _context.Properties
                    .Where(p => p.SiteAssignedId.ToString() == officer.Id)
                    .Select(p => p.Id)
                    .ToListAsync();

                var revenue = propertyIds.Any()
                    ? await _context.Payments
                        .Where(p => propertyIds.Contains(p.PropertyId ?? 0) &&
                                   p.Date.Month == currentMonth &&
                                   p.Date.Year == currentYear &&
                                   p.Status == "Verified")
                        .SumAsync(p => p.Amount)
                    : 0m;

                var commission = await _context.Commissions
                    .Where(c => c.OfficerId == officer.Id &&
                               c.CommissionDate.Month == currentMonth &&
                               c.CommissionDate.Year == currentYear)
                    .SumAsync(c => c.OfficerAmount);

                var occupiedUnits = propertyIds.Any()
                    ? await _context.Units
                        .CountAsync(u => propertyIds.Contains(u.PropertyId) && u.Status == UnitStatus.Occupied)
                    : 0;

                var vacantUnits = propertyIds.Any()
                    ? await _context.Units
                        .CountAsync(u => propertyIds.Contains(u.PropertyId) && u.Status == UnitStatus.Vacant)
                    : 0;

                totalRevenue += revenue;
                totalCommission += commission;
                totalProperties += propertyIds.Count;

                teamMetrics.Add(new
                {
                    Officer = officer.Name,
                    Properties = propertyIds.Count,
                    Occupied = occupiedUnits,
                    Vacant = vacantUnits,
                    Revenue = revenue,
                    Commission = commission
                });
            }

            ViewBag.TeamMetrics = teamMetrics;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalCommission = totalCommission;
            ViewBag.TotalProperties = totalProperties;
            ViewBag.TotalOfficers = officers.Count;
            ViewBag.UserRole = user.Role;

            return View();
        }
    }
}
