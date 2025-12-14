namespace HPMS
{
    public class Unit
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }
        public Property Property { get; set; }
        public string Code { get; set; } // Unit number/code
        public decimal Rent { get; set; }
        public UnitStatus Status { get; set; }
        public string TenantId { get; set; }
        public ApplicationUser Tenant { get; set; }
        //public ApplicationUser Tenant { get; set; }
    }

    public enum UnitStatus
    {
        Occupied,
        Vacant,
        Maintenance
    }

}