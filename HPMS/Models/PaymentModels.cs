namespace HPMS.Models
{
    public class PaymentFilter
    {
        public int? Year { get; set; } = DateTime.Now.Year;
        public int? Month { get; set; }
        public int? StartMonth { get; set; }
        public int? EndMonth { get; set; }
        public string? District { get; set; }
        public string? Region { get; set; }
        public int? PropertyId { get; set; }
        public string? PaymentStatus { get; set; }
        public string? PaymentType { get; set; }
    }

    public class PaymentViewModel
    {
        public decimal TotalPayments { get; set; }
        public decimal TotalRent { get; set; }
        public decimal TotalDeposits { get; set; }
        public decimal TotalServiceCharges { get; set; }
        public int PaymentCount { get; set; }
        public List<PaymentSummary> Payments { get; set; } = new List<PaymentSummary>();
        public List<MonthlyPaymentStats> MonthlyStats { get; set; } = new List<MonthlyPaymentStats>();
    }

    public class PaymentSummary
    {
        public int PaymentId { get; set; }
        public DateTime Date { get; set; }
        public string PropertyName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = string.Empty;
        public string TenantName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string PaymentType { get; set; } = string.Empty;
        public string PaymentChannel { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ReferenceNumber { get; set; } = string.Empty;
    }

    public class MonthlyPaymentStats
    {
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int PaymentCount { get; set; }
    }
}
