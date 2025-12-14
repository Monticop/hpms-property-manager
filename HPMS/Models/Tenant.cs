using HPMS.Areas.Identity.Data;


namespace HPMS
{
    public class Tenant
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string? ApplicationUserId { get; set; }
        public ApplicationUser? ApplicationUser { get; set; }

        public int PropertyId { get; set; }
        public string Status { get; set; } // "Active", "Inactive"
    }
}
