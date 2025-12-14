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
    public class PaymentsController : Controller
    {
        private readonly IPaymentService _paymentService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public PaymentsController(IPaymentService paymentService, UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _paymentService = paymentService;
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index(PaymentFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var userRole = user.Role;
            var userId = user.Id;

            var viewModel = await _paymentService.GetPaymentsAsync(filter, userRole, userId);
            await PopulateFilterDropdowns(filter, userRole, userId);

            ViewBag.CurrentFilter = filter;
            return View(viewModel);
        }

        public async Task<IActionResult> ExportToExcel(PaymentFilter filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var viewModel = await _paymentService.GetPaymentsAsync(filter, user.Role, user.Id);

            var csv = new StringBuilder();
            csv.AppendLine("Date,Property,Unit,Tenant,Amount,Type,Channel,Status,Reference");

            foreach (var payment in viewModel.Payments)
            {
                csv.AppendLine($"{payment.Date:yyyy-MM-dd},{payment.PropertyName},{payment.UnitCode},{payment.TenantName},{payment.Amount:F2},{payment.PaymentType},{payment.PaymentChannel},{payment.Status},{payment.ReferenceNumber}");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"Payments_{DateTime.Now:yyyyMMdd}.csv");
        }

        private async Task PopulateFilterDropdowns(PaymentFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            // Years
            var years = Enumerable.Range(DateTime.Now.Year - 5, 6).Reverse().ToList();
            ViewBag.Years = years;

            // Months
            ViewBag.Months = Enumerable.Range(1, 12)
                .Select(m => new { Value = m, Text = new DateTime(2000, m, 1).ToString("MMMM") })
                .ToList();

            // Properties
            var properties = await _paymentService.GetPropertiesForUserAsync(userRole, userId);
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

            // Payment Statuses
            ViewBag.PaymentStatuses = Enum.GetNames(typeof(PaymentStatus)).ToList();

            // Payment Types
            ViewBag.PaymentTypes = Enum.GetNames(typeof(PaymentType)).ToList();
        }
    }
}
