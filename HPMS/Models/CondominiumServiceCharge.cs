using System;
using System.Collections.Generic;

namespace HPMS
{
    public class CondominiumServiceCharge
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }
        public Property Property { get; set; }
        
        // Period information
        public int Month { get; set; }
        public int Year { get; set; }
        
        // Service charge rates and calculations
        public decimal ChargePerUnit { get; set; }
        public int TotalUnits { get; set; }
        public decimal ExpectedCollection { get; set; }
        public decimal TotalCollected { get; set; }
        public decimal CollectionRate { get; set; } // Percentage collected
        
        // Expense breakdown (from your Olive Homes example)
        public decimal WaterBills { get; set; }
        public decimal CommonAreaElectricity { get; set; }
        public decimal SecurityServices { get; set; }
        public decimal CleaningItems { get; set; }
        public decimal CaretakerWages { get; set; }
        public decimal CleanerWages { get; set; }
        public decimal GarbageCollection { get; set; }
        public decimal ManagementFees { get; set; }
        public decimal OtherMaintenance { get; set; }
        
        // Totals
        public decimal TotalExpenses { get; set; }
        public decimal SurplusDeficit { get; set; }
        
        // Management fee structure (fixed monthly as per your docs)
        public decimal FixedManagementFee { get; set; } // e.g., 600,000 for Olive Homes
        
        // Distribution of management revenue (60% Company, 20% Referrer, 10% Active Referrer, 10% Property Officer)
        public decimal CompanyRevenue { get; set; }
        public decimal ReferrerCommission { get; set; }
        public decimal ActiveReferrerCommission { get; set; }
        public decimal PropertyOfficerCommission { get; set; }
        
        // Reporting
        public string ReportUrl { get; set; }
        public DateTime GeneratedDate { get; set; } = DateTime.Now;
        public bool ReportSentToOwners { get; set; } = false;
        public DateTime? ReportSentDate { get; set; }
        
        // Navigation properties
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }
}