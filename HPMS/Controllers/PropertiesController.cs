using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using HPMS.Areas.Identity.Data;
using HPMS.Services;
using HPMS;

namespace HPMS.Controllers
{
    [Authorize]
    public class PropertiesController : Controller
    {
        private readonly IPropertyService _propertyService;
        private readonly UserManager<ApplicationUser> _userManager;

        public PropertiesController(IPropertyService propertyService, UserManager<ApplicationUser> userManager)
        {
            _propertyService = propertyService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            // FIXED: Use user.Role directly (no parsing needed since it's already an enum)
            var properties = await _propertyService.GetPropertiesByUserAsync(user.Id, user.Role);
            return View(properties);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var property = await _propertyService.GetPropertyByIdAsync(id);
            if (property == null)
            {
                return NotFound();
            }
            return View(property);
        }

        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Manager")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Manager")]
        public async Task<IActionResult> Create(Property property)
        {
            if (ModelState.IsValid)
            {
                await _propertyService.CreatePropertyAsync(property);
                return RedirectToAction("Index");
            }
            return View(property);
        }
    }
}