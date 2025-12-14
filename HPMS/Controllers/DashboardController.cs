using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using HPMS.Areas.Identity.Data;
using HPMS.Services;

[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly IWhatsAppService _whatsAppService;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(
        IDashboardService dashboardService, 
        IWhatsAppService whatsAppService, 
        UserManager<ApplicationUser> userManager)
    {
        _dashboardService = dashboardService;
        _whatsAppService = whatsAppService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

        // Convert between the two UserRole enums
        var userRole = (HPMS.UserRole)Enum.Parse(typeof(HPMS.UserRole), user.Role.ToString());
        var dashboardData = await _dashboardService.GetDashboardDataAsync(user.Id, userRole);
        
        ViewBag.UserRole = user.Role.ToString();
        ViewBag.UserName = user.UserName ?? user.Email;
        
        return View(dashboardData);
    }

    [HttpPost]
    public async Task<IActionResult> SendWhatsAppNotification(string phoneNumber, string message)
    {
        var result = await _whatsAppService.SendMessageAsync(phoneNumber, message);
        return Json(new { success = result });
    }

    [HttpGet]
    public async Task<JsonResult> GetDashboardStats()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Json(null);

        // Convert between the two UserRole enums
        var userRole = (HPMS.UserRole)Enum.Parse(typeof(HPMS.UserRole), user.Role.ToString());
        var stats = await _dashboardService.GetDashboardDataAsync(user.Id, userRole);
        
        return Json(new {
            totalProperties = stats.TotalProperties,
            occupiedUnits = stats.OccupiedUnits,
            vacantUnits = stats.VacantUnits,
            pendingMaintenance = stats.PendingMaintenance,
            pendingApprovals = stats.PendingApprovals,
            monthlyRevenue = stats.MonthlyRevenue,
            outstandingArrears = stats.OutstandingArrears
        });
    }
}