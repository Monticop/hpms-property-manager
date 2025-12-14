namespace HPMS.Models
{
    public class MaintenanceFilter
    {
        public int? Year { get; set; } = DateTime.Now.Year;
        public int? Month { get; set; }
        public string? District { get; set; }
        public string? Region { get; set; }
        public int? PropertyId { get; set; }
        public string? Status { get; set; }
        public string? Priority { get; set; }
        public int? AssignedToId { get; set; }
    }

    public class MaintenanceViewModel
    {
        public int TotalRequests { get; set; }
        public int PendingRequests { get; set; }
        public int InProgressRequests { get; set; }
        public int CompletedRequests { get; set; }
        public decimal TotalCost { get; set; }
        public List<MaintenanceSummary> Requests { get; set; } = new List<MaintenanceSummary>();
        public List<TechnicianWorkload> TechnicianWorkloads { get; set; } = new List<TechnicianWorkload>();
    }

    public class MaintenanceSummary
    {
        public int RequestId { get; set; }
        public DateTime RequestDate { get; set; }
        public string PropertyName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = string.Empty;
        public string TenantName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string? AssignedToName { get; set; }
        public DateTime? ScheduledDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public decimal? Cost { get; set; }
    }

    public class TechnicianWorkload
    {
        public string TechnicianName { get; set; } = string.Empty;
        public int AssignedCount { get; set; }
        public int CompletedCount { get; set; }
        public int PendingCount { get; set; }
    }
}
