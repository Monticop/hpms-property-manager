namespace HPMS
{
    public class WorkOrder
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }
        public Property Property { get; set; }
        public string TenantId { get; set; }
        public ApplicationUser Tenant { get; set; }
        public string Type { get; set; } // Plumbing, Electrical, etc.
        public string Description { get; set; }
        public string Photos { get; set; } // JSON array of photo URLs
        public string TechnicianId { get; set; }
        public ApplicationUser Technician { get; set; }
        public decimal? Quotation { get; set; }
        public decimal? Cost { get; set; }
        public WorkOrderStatus Status { get; set; }
        public string ApprovalStage { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public string? ApprovalComments { get; set; }
        public string? Priority { get; set; } = "Medium"; // Urgent, High, Medium, Low
        public string? AssignedTo { get; set; } // Technician name
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? CompletedDate { get; set; }
    }

    public enum WorkOrderStatus
    {
        Pending,
        WaitingApproval,
        Approved,
        InProgress,
        Completed,
        Rejected
    }

}
