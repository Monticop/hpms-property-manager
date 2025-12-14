using System;
using System.Collections.Generic;
using HPMS.Areas.Identity.Data;

namespace HPMS
{
    public class Payment
    {
        public int Id { get; set; }
        public int? RentAgreementId { get; set; }
        public RentAgreement? RentAgreement { get; set; }
        public int? PropertyId { get; set; }
        public Property? Property { get; set; }
        public int? UnitId { get; set; }
        public Unit Unit { get; set; }
        
        // Tenant reference
        public string? TenantId { get; set; }
        public ApplicationUser? Tenant { get; set; }
        
        // Payment details
        public DateTime Date { get; set; } = DateTime.Now;
        public decimal Amount { get; set; }
        public string PaymentType { get; set; } // Rent, ServiceCharge, Deposit, Other
        public string PaymentChannel { get; set; } // BankTransfer, MobileMoney, Cash, Cheque
        public string ReferenceNumber { get; set; }
        public string ProofOfPaymentUrl { get; set; }
        
        // For service charge payments (condominiums)
        public bool IsServiceCharge { get; set; } = false;
        public int? CondominiumServiceChargeId { get; set; }
        public CondominiumServiceCharge CondominiumServiceCharge { get; set; }
        
        // Recording information
        public string RecordedById { get; set; }
        public ApplicationUser RecordedBy { get; set; }
        public DateTime RecordedDate { get; set; } = DateTime.Now;
        
        // Status
        public string Status { get; set; } // Pending, Verified, Rejected
        public bool IsVerified { get; set; } = false;
        public DateTime? VerifiedDate { get; set; }
        
        // Navigation properties
        public ICollection<Commission> Commissions { get; set; } = new List<Commission>();
    }
}
