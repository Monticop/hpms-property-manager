using HPMS.Areas.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace HPMS.Pages.Property_Officer
{
    [Authorize(Roles = "PropertyOfficer")]
    public class RecordPaymentsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public RecordPaymentsModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public SelectList PropertyOptions { get; set; } = default!;
        public SelectList UnitOptions { get; set; } = default!;

        public class InputModel
        {
            [Required]
            public int PropertyId { get; set; }
            public int? UnitId { get; set; }
            [Required]
            [Range(0.01, double.MaxValue)]
            public decimal Amount { get; set; }
            [Required]
            public string PaymentType { get; set; } = "Rent";
            [Required]
            public string PaymentChannel { get; set; } = "BankTransfer";
            [Required]
            public string ReferenceNumber { get; set; } = string.Empty;
            public string? ProofOfPaymentUrl { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            await LoadDropdowns();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdowns();
                return Page();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var property = await _context.Properties
                .Include(p => p.Units)
                .FirstOrDefaultAsync(p => p.Id == Input.PropertyId);

            if (property == null)
            {
                ModelState.AddModelError(string.Empty, "Property not found.");
                await LoadDropdowns();
                return Page();
            }

            // Ensure officer is assigned to this property
            if (property.SiteAssignedId?.ToString() != user.Id)
            {
                ModelState.AddModelError(string.Empty, "You are not assigned to this property.");
                await LoadDropdowns();
                return Page();
            }

            var payment = new Payment
            {
                PropertyId = Input.PropertyId,
                UnitId = Input.UnitId,
                Amount = Input.Amount,
                PaymentType = Input.PaymentType,
                PaymentChannel = Input.PaymentChannel,
                ReferenceNumber = Input.ReferenceNumber,
                ProofOfPaymentUrl = Input.ProofOfPaymentUrl ?? string.Empty,
                RecordedById = user.Id,
                Status = "Verified",
                IsVerified = true,
                Date = DateTime.Now,
                RecordedDate = DateTime.Now
            };

            // Attach tenant if unit selected
            if (Input.UnitId.HasValue)
            {
                var unit = await _context.Units
                    .Include(u => u.Tenant)
                    .FirstOrDefaultAsync(u => u.Id == Input.UnitId.Value);
                if (unit != null)
                {
                    payment.TenantId = unit.TenantId;
                }
            }

            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Payment recorded successfully.";
            return RedirectToPage("/Property Officer/index");
        }

        private async Task LoadDropdowns()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var properties = await _context.Properties
                .Where(p => p.SiteAssignedId.ToString() == userId)
                .ToListAsync();

            PropertyOptions = new SelectList(properties, "Id", "Name");

            var units = await _context.Units
                .Where(u => properties.Select(p => p.Id).Contains(u.PropertyId))
                .Select(u => new { u.Id, u.Code })
                .ToListAsync();

            UnitOptions = new SelectList(units, "Id", "Code");
        }
    }
}
