using Microsoft.AspNetCore.Identity;

namespace HPMS.Areas.Identity.Data
{
    public class ApplicationUser : IdentityUser
    {
        //public string Role { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        //public string? NIN { get; set; }
        //public string? TIN { get; set; }
        public string? PhotoUrl { get; set; }
        public int? SiteAssignedId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public  UserRole Role { get; set; }
        // Add missing properties
        public string? SupervisorId { get; set; }
        public ApplicationUser? Supervisor { get; set; }
        public string? ReferrerId { get; set; }
        public ApplicationUser? Referrer { get; set; }
        public bool IsActive { get; set; } = true;
    }
    public enum UserRole
    {
        SuperAdmin,
        Admin,
        Manager,
        Technician,
        Tenant,
        Owner,
        Supervisor,
        Referrer,
        PropertyOfficer
    }
}