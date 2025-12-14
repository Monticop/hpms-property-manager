using HPMS.Models;
using Microsoft.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using System.Globalization;
using System.Text;

namespace HPMS.Services
{
    public class ReportService : IReportService
    {
        private readonly ApplicationDbContext _context;

        public ReportService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ReportViewModel> GenerateReportAsync(ReportFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var report = new ReportViewModel
            {
                ReportTitle = $"{filter.ReportType} Report",
                ReportPeriod = $"{GetMonthName(filter.StartMonth ?? 1)} - {GetMonthName(filter.EndMonth ?? 12)} {filter.Year}",
                GeneratedDate = DateTime.Now
            };

            switch (filter.ReportType)
            {
                case "Revenue":
                    await PopulateRevenueReport(report, filter, userRole, userId);
                    break;
                case "Occupancy":
                    await PopulateOccupancyReport(report, filter, userRole, userId);
                    break;
                case "Payments":
                    await PopulatePaymentReport(report, filter, userRole, userId);
                    break;
                case "Maintenance":
                    await PopulateMaintenanceReport(report, filter, userRole, userId);
                    break;
            }

            return report;
        }

        private async Task PopulateRevenueReport(ReportViewModel report, ReportFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var paymentsQuery = GetFilteredQuery<Payment>(_context.Payments.Include(p => p.Property), filter, userRole, userId);
            var payments = await paymentsQuery
                .Where(p => p.Date.Year == filter.Year && p.Date.Month >= (filter.StartMonth ?? 1) && p.Date.Month <= (filter.EndMonth ?? 12))
                .ToListAsync();

            report.TotalRevenue = payments.Where(p => p.Status == "Completed").Sum(p => p.Amount);
            report.TotalExpenses = 0; // Would calculate from expenses table
            report.NetIncome = report.TotalRevenue - report.TotalExpenses;

            // Monthly breakdown
            var monthlyData = payments
                .Where(p => p.Status == "Completed")
                .GroupBy(p => p.Date.Month)
                .Select(g => new MonthlyRevenueData
                {
                    Month = g.Key,
                    MonthName = GetMonthName(g.Key),
                    Revenue = g.Sum(p => p.Amount),
                    Expenses = 0,
                    NetIncome = g.Sum(p => p.Amount)
                })
                .OrderBy(m => m.Month)
                .ToList();

            report.MonthlyRevenue = monthlyData;
        }

        private async Task PopulateOccupancyReport(ReportViewModel report, ReportFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var propertiesQuery = GetFilteredQuery<Property>(_context.Properties.Include(p => p.Units), filter, userRole, userId);
            var properties = await propertiesQuery.ToListAsync();

            report.TotalUnits = properties.Sum(p => p.Units.Count);
            report.OccupiedUnits = properties.Sum(p => p.Units.Count(u => u.Status == UnitStatus.Occupied));
            report.VacantUnits = report.TotalUnits - report.OccupiedUnits;
            report.OccupancyRate = report.TotalUnits > 0 ? (report.OccupiedUnits * 100.0m / report.TotalUnits) : 0;

            report.PropertyOccupancy = properties.Select(p => new PropertyOccupancyData
            {
                PropertyName = p.Name,
                TotalUnits = p.Units.Count,
                OccupiedUnits = p.Units.Count(u => u.Status == UnitStatus.Occupied),
                OccupancyRate = p.Units.Count > 0 ? (p.Units.Count(u => u.Status == UnitStatus.Occupied) * 100.0m / p.Units.Count) : 0
            }).ToList();
        }

        private async Task PopulatePaymentReport(ReportViewModel report, ReportFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var paymentsQuery = GetFilteredQuery<Payment>(_context.Payments.Include(p => p.Property), filter, userRole, userId);
            var payments = await paymentsQuery
                .Where(p => p.Date.Year == filter.Year && p.Date.Month >= (filter.StartMonth ?? 1) && p.Date.Month <= (filter.EndMonth ?? 12))
                .Where(p => p.Status == "Completed")
                .ToListAsync();

            report.TotalPayments = payments.Sum(p => p.Amount);
            report.PaymentCount = payments.Count;

            report.PaymentBreakdown = payments
                .GroupBy(p => p.PaymentType)
                .Select(g => new PaymentTypeBreakdown
                {
                    PaymentType = g.Key,
                    Amount = g.Sum(p => p.Amount),
                    Count = g.Count()
                })
                .OrderByDescending(p => p.Amount)
                .ToList();
        }

        private async Task PopulateMaintenanceReport(ReportViewModel report, ReportFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var workOrdersQuery = GetFilteredQuery<WorkOrder>(_context.WorkOrders.Include(w => w.Property), filter, userRole, userId);
            var workOrders = await workOrdersQuery
                .Where(w => w.CreatedDate.Year == filter.Year && w.CreatedDate.Month >= (filter.StartMonth ?? 1) && w.CreatedDate.Month <= (filter.EndMonth ?? 12))
                .ToListAsync();

            report.TotalMaintenanceRequests = workOrders.Count;
            report.CompletedRequests = workOrders.Count(w => w.Status == WorkOrderStatus.Completed);
            report.PendingRequests = workOrders.Count(w => w.Status != WorkOrderStatus.Completed);
            report.TotalMaintenanceCost = workOrders.Where(w => w.Cost.HasValue).Sum(w => w.Cost.Value);

            report.MaintenanceBreakdown = workOrders
                .GroupBy(w => w.Type)
                .Select(g => new MaintenanceTypeBreakdown
                {
                    Type = g.Key,
                    Count = g.Count(),
                    TotalCost = g.Where(w => w.Cost.HasValue).Sum(w => w.Cost.Value)
                })
                .OrderByDescending(m => m.Count)
                .ToList();
        }

        public async Task<List<Property>> GetPropertiesForUserAsync(HPMS.Areas.Identity.Data.UserRole userRole, string userId)
        {
            var query = _context.Properties.AsQueryable();

            switch (userRole)
            {
                case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                    break;
                case HPMS.Areas.Identity.Data.UserRole.Owner:
                case HPMS.Areas.Identity.Data.UserRole.Manager:
                    query = query.Where(p => p.OwnerId == userId);
                    break;
                default:
                    return new List<Property>();
            }

            return await query.OrderBy(p => p.Name).ToListAsync();
        }

        public async Task<byte[]> GeneratePdfReportAsync(ReportViewModel report)
        {
            // Simple HTML to PDF conversion (in production, use a library like DinkToPdf, iTextSharp, or PuppeteerSharp)
            var html = GenerateHtmlReport(report);
            var bytes = Encoding.UTF8.GetBytes(html);
            return await Task.FromResult(bytes);
        }

        private string GenerateHtmlReport(ReportViewModel report)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html><head>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: Arial, sans-serif; margin: 40px; }");
            sb.AppendLine("h1 { color: #2563eb; border-bottom: 3px solid #2563eb; padding-bottom: 10px; }");
            sb.AppendLine("table { width: 100%; border-collapse: collapse; margin: 20px 0; }");
            sb.AppendLine("th, td { border: 1px solid #ddd; padding: 12px; text-align: left; }");
            sb.AppendLine("th { background-color: #2563eb; color: white; }");
            sb.AppendLine(".summary { background-color: #f3f4f6; padding: 20px; margin: 20px 0; border-radius: 8px; }");
            sb.AppendLine(".metric { display: inline-block; margin: 10px 20px; }");
            sb.AppendLine(".metric-label { font-size: 14px; color: #6b7280; }");
            sb.AppendLine(".metric-value { font-size: 24px; font-weight: bold; color: #1f2937; }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head><body>");
            
            sb.AppendLine($"<h1>{report.ReportTitle}</h1>");
            sb.AppendLine($"<p><strong>Period:</strong> {report.ReportPeriod}</p>");
            sb.AppendLine($"<p><strong>Generated:</strong> {report.GeneratedDate:yyyy-MM-dd HH:mm}</p>");
            sb.AppendLine($"<p><strong>Generated By:</strong> {report.GeneratedBy}</p>");

            sb.AppendLine("<div class='summary'>");
            
            if (report.MonthlyRevenue.Any())
            {
                sb.AppendLine("<h2>Revenue Summary</h2>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Total Revenue</div><div class='metric-value'>{report.TotalRevenue:C}</div></div>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Total Expenses</div><div class='metric-value'>{report.TotalExpenses:C}</div></div>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Net Income</div><div class='metric-value'>{report.NetIncome:C}</div></div>");
                
                sb.AppendLine("<h3>Monthly Breakdown</h3>");
                sb.AppendLine("<table><tr><th>Month</th><th>Revenue</th><th>Expenses</th><th>Net Income</th></tr>");
                foreach (var month in report.MonthlyRevenue)
                {
                    sb.AppendLine($"<tr><td>{month.MonthName}</td><td>{month.Revenue:C}</td><td>{month.Expenses:C}</td><td>{month.NetIncome:C}</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            if (report.PropertyOccupancy.Any())
            {
                sb.AppendLine("<h2>Occupancy Summary</h2>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Total Units</div><div class='metric-value'>{report.TotalUnits}</div></div>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Occupied</div><div class='metric-value'>{report.OccupiedUnits}</div></div>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Occupancy Rate</div><div class='metric-value'>{report.OccupancyRate:F1}%</div></div>");
                
                sb.AppendLine("<h3>Property Breakdown</h3>");
                sb.AppendLine("<table><tr><th>Property</th><th>Total Units</th><th>Occupied</th><th>Occupancy Rate</th></tr>");
                foreach (var prop in report.PropertyOccupancy)
                {
                    sb.AppendLine($"<tr><td>{prop.PropertyName}</td><td>{prop.TotalUnits}</td><td>{prop.OccupiedUnits}</td><td>{prop.OccupancyRate:F1}%</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            if (report.PaymentBreakdown.Any())
            {
                sb.AppendLine("<h2>Payment Summary</h2>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Total Payments</div><div class='metric-value'>{report.TotalPayments:C}</div></div>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Payment Count</div><div class='metric-value'>{report.PaymentCount}</div></div>");
                
                sb.AppendLine("<h3>Payment Type Breakdown</h3>");
                sb.AppendLine("<table><tr><th>Payment Type</th><th>Amount</th><th>Count</th></tr>");
                foreach (var payment in report.PaymentBreakdown)
                {
                    sb.AppendLine($"<tr><td>{payment.PaymentType}</td><td>{payment.Amount:C}</td><td>{payment.Count}</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            if (report.MaintenanceBreakdown.Any())
            {
                sb.AppendLine("<h2>Maintenance Summary</h2>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Total Requests</div><div class='metric-value'>{report.TotalMaintenanceRequests}</div></div>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Completed</div><div class='metric-value'>{report.CompletedRequests}</div></div>");
                sb.AppendLine($"<div class='metric'><div class='metric-label'>Total Cost</div><div class='metric-value'>{report.TotalMaintenanceCost:C}</div></div>");
                
                sb.AppendLine("<h3>Maintenance Type Breakdown</h3>");
                sb.AppendLine("<table><tr><th>Type</th><th>Count</th><th>Total Cost</th></tr>");
                foreach (var maint in report.MaintenanceBreakdown)
                {
                    sb.AppendLine($"<tr><td>{maint.Type}</td><td>{maint.Count}</td><td>{maint.TotalCost:C}</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            sb.AppendLine("</div>");
            sb.AppendLine("</body></html>");
            
            return sb.ToString();
        }

        private IQueryable<T> GetFilteredQuery<T>(IQueryable<T> query, ReportFilter filter, HPMS.Areas.Identity.Data.UserRole userRole, string userId) where T : class
        {
            // Role-based filtering
            if (typeof(T) == typeof(Payment))
            {
                var paymentQuery = query as IQueryable<Payment>;
                switch (userRole)
                {
                    case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                        break;
                    case HPMS.Areas.Identity.Data.UserRole.Owner:
                    case HPMS.Areas.Identity.Data.UserRole.Manager:
                        paymentQuery = paymentQuery.Where(p => p.Property.OwnerId == userId);
                        break;
                }
                
                if (filter.PropertyId.HasValue)
                    paymentQuery = paymentQuery.Where(p => p.PropertyId == filter.PropertyId.Value);
                if (!string.IsNullOrEmpty(filter.District))
                    paymentQuery = paymentQuery.Where(p => p.Property.District == filter.District);
                if (!string.IsNullOrEmpty(filter.Region))
                    paymentQuery = paymentQuery.Where(p => p.Property.Region == filter.Region);
                
                return paymentQuery as IQueryable<T>;
            }
            else if (typeof(T) == typeof(Property))
            {
                var propertyQuery = query as IQueryable<Property>;
                switch (userRole)
                {
                    case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                        break;
                    case HPMS.Areas.Identity.Data.UserRole.Owner:
                    case HPMS.Areas.Identity.Data.UserRole.Manager:
                        propertyQuery = propertyQuery.Where(p => p.OwnerId == userId);
                        break;
                }
                
                if (filter.PropertyId.HasValue)
                    propertyQuery = propertyQuery.Where(p => p.Id == filter.PropertyId.Value);
                if (!string.IsNullOrEmpty(filter.District))
                    propertyQuery = propertyQuery.Where(p => p.District == filter.District);
                if (!string.IsNullOrEmpty(filter.Region))
                    propertyQuery = propertyQuery.Where(p => p.Region == filter.Region);
                
                return propertyQuery as IQueryable<T>;
            }
            else if (typeof(T) == typeof(WorkOrder))
            {
                var workOrderQuery = query as IQueryable<WorkOrder>;
                switch (userRole)
                {
                    case HPMS.Areas.Identity.Data.UserRole.SuperAdmin:
                        break;
                    case HPMS.Areas.Identity.Data.UserRole.Owner:
                    case HPMS.Areas.Identity.Data.UserRole.Manager:
                        workOrderQuery = workOrderQuery.Where(w => w.Property.OwnerId == userId);
                        break;
                }
                
                if (filter.PropertyId.HasValue)
                    workOrderQuery = workOrderQuery.Where(w => w.PropertyId == filter.PropertyId.Value);
                if (!string.IsNullOrEmpty(filter.District))
                    workOrderQuery = workOrderQuery.Where(w => w.Property.District == filter.District);
                if (!string.IsNullOrEmpty(filter.Region))
                    workOrderQuery = workOrderQuery.Where(w => w.Property.Region == filter.Region);
                
                return workOrderQuery as IQueryable<T>;
            }

            return query;
        }

        private string GetMonthName(int month)
        {
            return CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month);
        }
    }
}
