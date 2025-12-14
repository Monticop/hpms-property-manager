namespace HPMS
{
    public class Property
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string? GPSLocation { get; set; }
        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser Owner { get; set; } = null!;
        public decimal FeeRate { get; set; } // 5%-20%
        public string PaymentMode { get; set; } = string.Empty;
        public bool RequiresPreApproval { get; set; }
        public string PropertyType { get; set; } = string.Empty;
        public int TotalUnits { get; set; }
        public DateTime DateAdded { get; set; } = DateTime.Now;
        public string? Description { get; set; }
        public int? SiteAssignedId { get; set; }
        public ApplicationUser? SiteAssigned { get; set; }
        
        // Add referrer tracking
        public string? ReferrerId { get; set; }
        public ApplicationUser? Referrer { get; set; }
        
        public ICollection<Unit> Units { get; set; } = new List<Unit>();
        public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public enum PropertyType
    {
        Rental,
        Condominium
    }

    public enum PaymentMode
    {
        OwnerDirect,
        HPMSCollection
    }

}
