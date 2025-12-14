namespace HPMS
{
    public class MaintenanceRequest
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }
        public string Description { get; set; }
        public string Status { get; set; } // "Pending", "In Progress", "Completed"
        public string? AssignedToTechnicianId { get; set; } // NEW field
    }
}
