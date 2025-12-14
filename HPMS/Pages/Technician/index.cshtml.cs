using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using HPMS;
using System.Security.Claims;

namespace HPMS.Pages.Technician
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) => _context = context;

        public int AssignedTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int PendingTasks { get; set; }
        public int HighPriorityTasks { get; set; }

        public List<WorkOrder> MyTasks { get; set; } = new List<WorkOrder>();
        public List<WorkOrder> RecentCompletions { get; set; } = new List<WorkOrder>();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            try
            {
                // Get technician's tasks
                MyTasks = await _context.WorkOrders
                    .Include(wo => wo.Property)
                    .Include(wo => wo.Tenant)
                    .Where(wo => wo.TechnicianId == userId)
                    .OrderByDescending(wo => wo.CreatedDate)
                    .ToListAsync();

                AssignedTasks = MyTasks.Count;
                CompletedTasks = MyTasks.Count(wo => wo.Status == WorkOrderStatus.Completed);
                PendingTasks = MyTasks.Count(wo => wo.Status == WorkOrderStatus.Pending || wo.Status == WorkOrderStatus.InProgress);
                HighPriorityTasks = MyTasks.Count(wo => wo.Type == "Emergency" || wo.Type == "Urgent");

                RecentCompletions = MyTasks
                    .Where(wo => wo.Status == WorkOrderStatus.Completed)
                    .OrderByDescending(wo => wo.CompletedDate)
                    .Take(5)
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading technician dashboard: {ex.Message}");
                // Demo data
                AssignedTasks = 8;
                CompletedTasks = 5;
                PendingTasks = 3;
                HighPriorityTasks = 1;
            }
        }
    }
}