namespace HPMS.Models
{
    public class TenantFilter
    {
        public string? District { get; set; }
        public string? Region { get; set; }
        public int? PropertyId { get; set; }
        public string? Status { get; set; }
        public bool? HasActiveAgreement { get; set; }
        public bool? HasOutstandingBalance { get; set; }
    }

    public class TenantViewModel
    {
        public int TotalTenants { get; set; }
        public int ActiveTenants { get; set; }
        public int InactiveTenants { get; set; }
        public decimal TotalOutstanding { get; set; }
        public List<TenantSummary> Tenants { get; set; } = new List<TenantSummary>();
    }

    public class TenantSummary
    {
        public string TenantId { get; set; } = string.Empty;
        public string TenantName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string PropertyName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = string.Empty;
        public decimal RentAmount { get; set; }
        public DateTime? LeaseStart { get; set; }
        public DateTime? LeaseEnd { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal TotalPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public int DaysUntilLeaseEnd { get; set; }
    }
}
