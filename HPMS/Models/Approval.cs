using System;

namespace HPMS
{
    public class Approval
    {
        public int Id { get; set; }
        public string RequestType { get; set; }
        public string RequestedBy { get; set; }
        public DateTime RequestedDate { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovalDate { get; set; }
        public string Status { get; set; } // "Pending", "Approved", "Rejected"
    }
}
