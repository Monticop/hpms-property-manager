using HPMS.Areas.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HPMS.Controllers
{
    [Authorize]
    public class ApprovalsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ApprovalsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var role = user.Role;
            var userId = user.Id;

            List<WorkOrder> pendingApprovals = new List<WorkOrder>();
            List<Expense> pendingExpenses = new List<Expense>();

            switch (role)
            {
                case Areas.Identity.Data.UserRole.Supervisor:
                    // Get properties managed by supervised officers
                    var officerIds = await _context.Users
                        .Where(u => u.SupervisorId == userId && u.Role == Areas.Identity.Data.UserRole.PropertyOfficer)
                        .Select(u => u.Id)
                        .ToListAsync();

                    var propertyIds = await _context.Properties
                        .Where(p => p.SiteAssignedId.HasValue && officerIds.Contains(p.SiteAssignedId.Value.ToString()))
                        .Select(p => p.Id)
                        .ToListAsync();

                    // Work orders < 100K
                    pendingApprovals = await _context.WorkOrders
                        .Include(wo => wo.Property)
                        .Include(wo => wo.Technician)
                        .Where(wo => propertyIds.Contains(wo.PropertyId) && 
                                    wo.Status == WorkOrderStatus.WaitingApproval && 
                                    wo.Cost < 100000)
                        .OrderByDescending(wo => wo.CreatedDate)
                        .ToListAsync();

                    // Expenses < 100K
                    pendingExpenses = await _context.Expenses
                        .Include(e => e.Property)
                        .Include(e => e.RecordedBy)
                        .Where(e => propertyIds.Contains(e.PropertyId) && 
                                   e.Status == ExpenseStatus.Pending && 
                                   e.Amount < 100000)
                        .OrderByDescending(e => e.RecordedDate)
                        .ToListAsync();
                    break;

                case Areas.Identity.Data.UserRole.Manager:
                    // Work orders 100K-250K
                    pendingApprovals = await _context.WorkOrders
                        .Include(wo => wo.Property)
                        .Include(wo => wo.Technician)
                        .Where(wo => wo.Status == WorkOrderStatus.WaitingApproval && 
                                    wo.Cost >= 100000 && 
                                    wo.Cost <= 250000)
                        .OrderByDescending(wo => wo.CreatedDate)
                        .ToListAsync();

                    // Expenses 100K-250K
                    pendingExpenses = await _context.Expenses
                        .Include(e => e.Property)
                        .Include(e => e.RecordedBy)
                        .Where(e => e.Status == ExpenseStatus.Pending && 
                                   e.Amount >= 100000 && 
                                   e.Amount <= 250000)
                        .OrderByDescending(e => e.RecordedDate)
                        .ToListAsync();
                    break;

                case Areas.Identity.Data.UserRole.SuperAdmin:
                    // Work orders > 250K
                    pendingApprovals = await _context.WorkOrders
                        .Include(wo => wo.Property)
                        .Include(wo => wo.Technician)
                        .Where(wo => wo.Status == WorkOrderStatus.WaitingApproval && 
                                    wo.Cost > 250000)
                        .OrderByDescending(wo => wo.CreatedDate)
                        .ToListAsync();

                    // Expenses > 250K
                    pendingExpenses = await _context.Expenses
                        .Include(e => e.Property)
                        .Include(e => e.RecordedBy)
                        .Where(e => e.Status == ExpenseStatus.Pending && 
                                   e.Amount > 250000)
                        .OrderByDescending(e => e.RecordedDate)
                        .ToListAsync();
                    break;
            }

            ViewBag.PendingWorkOrders = pendingApprovals;
            ViewBag.PendingExpenses = pendingExpenses;
            ViewBag.UserRole = role;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ApproveWorkOrder(int id, string comments)
        {
            var workOrder = await _context.WorkOrders.FindAsync(id);
            if (workOrder == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            
            workOrder.Status = WorkOrderStatus.Approved;
            workOrder.ApprovedBy = user.Id;
            workOrder.ApprovedDate = DateTime.Now;
            workOrder.ApprovalComments = comments;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Work order approved successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> RejectWorkOrder(int id, string comments)
        {
            var workOrder = await _context.WorkOrders.FindAsync(id);
            if (workOrder == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            
            workOrder.Status = WorkOrderStatus.Rejected;
            workOrder.ApprovedBy = user.Id;
            workOrder.ApprovedDate = DateTime.Now;
            workOrder.ApprovalComments = comments;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Work order rejected.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ApproveExpense(int id, string comments)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            
            expense.Status = ExpenseStatus.Approved;
            expense.ApprovedBy = user.Id;
            expense.ApprovedDate = DateTime.Now;
            expense.ApprovalComments = comments;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Expense approved successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> RejectExpense(int id, string comments)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            
            expense.Status = ExpenseStatus.Rejected;
            expense.ApprovedBy = user.Id;
            expense.ApprovedDate = DateTime.Now;
            expense.ApprovalComments = comments;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Expense rejected.";
            return RedirectToAction(nameof(Index));
        }
    }
}
