using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using System.Security.Claims;

namespace HPMS.Pages.Property_Officer
{
    [Authorize(Roles = "PropertyOfficer")]
    public class ComplaintsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ComplaintsModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public List<ComplaintItem> Complaints { get; set; } = new();

        [BindProperty]
        public string? ResolutionNotes { get; set; }
        public int SelectedComplaintId { get; set; }

        public class ComplaintItem
        {
            public int Id { get; set; }
            public string PropertyName { get; set; }
            public string TenantName { get; set; }
            public string Description { get; set; }
            public DateTime CreatedDate { get; set; }
            public WorkOrderStatus Status { get; set; }
            public string Priority { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            var myProperties = await _context.Properties
                .Where(p => p.SiteAssignedId.ToString() == userId)
                .Select(p => p.Id)
                .ToListAsync();

            Complaints = await _context.WorkOrders
                .Include(wo => wo.Property)
                .Include(wo => wo.Tenant)
                .Where(wo => myProperties.Contains(wo.PropertyId) &&
                           wo.Type == "Complaint" &&
                           wo.Status != WorkOrderStatus.Completed)
                .OrderByDescending(wo => wo.CreatedDate)
                .Select(wo => new ComplaintItem
                {
                    Id = wo.Id,
                    PropertyName = wo.Property.Name,
                    TenantName = wo.Tenant.Name,
                    Description = wo.Description,
                    CreatedDate = wo.CreatedDate,
                    Status = wo.Status,
                    Priority = wo.Priority ?? "Medium"
                })
                .ToListAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostResolveAsync(int complaintId)
        {
            var complaint = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == complaintId);
            if (complaint == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var myProperties = await _context.Properties
                .Where(p => p.SiteAssignedId.ToString() == userId)
                .Select(p => p.Id)
                .ToListAsync();

            // Verify ownership
            if (!myProperties.Contains(complaint.PropertyId))
            {
                return Forbid();
            }

            complaint.Status = WorkOrderStatus.Completed;
            complaint.CompletedDate = DateTime.Now;
            complaint.ApprovalComments = ResolutionNotes ?? string.Empty;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Complaint marked as resolved.";

            return RedirectToPage();
        }
    }
}
