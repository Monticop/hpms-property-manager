// Models/RentAgreement.cs
namespace HPMS
{
    public class RentAgreement
    {
        public int Id { get; set; }
        public string TenantId { get; set; } = string.Empty;
        public ApplicationUser Tenant { get; set; } = null!;
        public int UnitId { get; set; }
        public Unit Unit { get; set; } = null!;
        public decimal RentAmount { get; set; }
        public decimal Deposit { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}