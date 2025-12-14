namespace HPMS.Models
{
    public class ReportViewModel
    {
        public string ReportTitle { get; set; } = string.Empty;
        public string ReportPeriod { get; set; } = string.Empty;
        public DateTime GeneratedDate { get; set; } = DateTime.Now;
        public string GeneratedBy { get; set; } = string.Empty;
        
        // Revenue Report Data
        public decimal TotalRevenue { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetIncome { get; set; }
        public List<MonthlyRevenueData> MonthlyRevenue { get; set; } = new List<MonthlyRevenueData>();
        
        // Occupancy Report Data
        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }
        public int VacantUnits { get; set; }
        public decimal OccupancyRate { get; set; }
        public List<PropertyOccupancyData> PropertyOccupancy { get; set; } = new List<PropertyOccupancyData>();
        
        // Payment Report Data
        public decimal TotalPayments { get; set; }
        public int PaymentCount { get; set; }
        public List<PaymentTypeBreakdown> PaymentBreakdown { get; set; } = new List<PaymentTypeBreakdown>();
        
        // Maintenance Report Data
        public int TotalMaintenanceRequests { get; set; }
        public int CompletedRequests { get; set; }
        public int PendingRequests { get; set; }
        public decimal TotalMaintenanceCost { get; set; }
        public List<MaintenanceTypeBreakdown> MaintenanceBreakdown { get; set; } = new List<MaintenanceTypeBreakdown>();
    }

    public class MonthlyRevenueData
    {
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public decimal Expenses { get; set; }
        public decimal NetIncome { get; set; }
    }

    public class PropertyOccupancyData
    {
        public string PropertyName { get; set; } = string.Empty;
        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }
        public decimal OccupancyRate { get; set; }
    }

    public class PaymentTypeBreakdown
    {
        public string PaymentType { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public int Count { get; set; }
    }

    public class MaintenanceTypeBreakdown
    {
        public string Type { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal TotalCost { get; set; }
    }
}
