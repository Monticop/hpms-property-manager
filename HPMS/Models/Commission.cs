namespace HPMS
{
    public class Commission
    {
        public int Id { get; set; }
        public int PaymentId { get; set; }
        public Payment Payment { get; set; }
        public string ReferrerId { get; set; }
        public ApplicationUser Referrer { get; set; }
        public string OfficerId { get; set; }
        public ApplicationUser Officer { get; set; }
        public string SupervisorId { get; set; }
        public ApplicationUser Supervisor { get; set; }
        
        // Commission percentages
        public decimal ReferrerPercentage { get; set; } = 20.0m;    // 20% - Person who referred property
        public decimal ActiveReferrerPercentage { get; set; } = 10.0m; // 10% - Person who referred and participates
        public decimal OfficerPercentage { get; set; } = 10.0m;     // 10% - Property Officer
        public decimal CompanyPercentage { get; set; } = 60.0m;     // 60% - Company
        
        // Calculated amounts
        public decimal ReferrerAmount { get; set; }
        public decimal ActiveReferrerAmount { get; set; }
        public decimal OfficerAmount { get; set; }
        public decimal CompanyAmount { get; set; }
        
        // Tax and deductions
        public decimal TaxDeductions { get; set; }
        public decimal NetAmount { get; set; }
        public DateTime CommissionDate { get; set; } = DateTime.Now;
        public bool IsPaid { get; set; } = false;
        public DateTime? PaidDate { get; set; }
    }
}