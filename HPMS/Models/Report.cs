namespace HPMS
{
    public class Report
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }
        public Property Property { get; set; }
        public string OwnerId { get; set; }
        public ApplicationUser Owner { get; set; }
        public string Period { get; set; } // e.g., "January 2024", "Q1 2024"
        public string ReportType { get; set; } // OwnerStatement, CompanyExpense, ConsolidatedProfit, ServiceCharge
        
        // Report status and approvals
        public string Status { get; set; } // Draft, PendingApproval, Approved, Sent
        public bool SupervisorApproval { get; set; } = false;
        public bool ManagerApproval { get; set; } = false;
        public DateTime? SentDate { get; set; }
        
        // Financial data for the report
        public decimal TotalCollections { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal ManagementFees { get; set; }
        public decimal NetAmount { get; set; }
        
        // File information
        public string ReportUrl { get; set; }
        public DateTime GeneratedDate { get; set; } = DateTime.Now;
        
        // For condominium service charge reports
        public decimal ServiceChargeCollected { get; set; }
        public decimal ServiceChargeExpenses { get; set; }
        public decimal ServiceChargeSurplusDeficit { get; set; }
    }
}