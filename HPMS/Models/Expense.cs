namespace HPMS
{
    public class Expense
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }
        public Property Property { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
        public ExpenseType ExpenseType { get; set; } // OwnerSide or CompanySide
        public ExpenseCategory Category { get; set; }
        public string ReceiptUrl { get; set; }
        public string PaymentReference { get; set; }
        public string RecordedById { get; set; }
        public ApplicationUser RecordedBy { get; set; }
        public ExpenseStatus Status { get; set; }
        public string ApprovedBy { get; set; }
        public string? ApprovalComments { get; set; }
        public DateTime RecordedDate { get; set; } = DateTime.Now;
        public DateTime? ApprovedDate { get; set; }
    }

    public enum ExpenseType
    {
        OwnerSide,
        CompanySide
    }

    public enum ExpenseCategory
    {
        // Owner-side categories
        CaretakerWages,
        Utilities,
        MinorRepairs,
        GarbageCollection,
        Painting,
        
        // Company-side categories
        OfficeRent,
        StaffSalaries,
        Transport,
        Internet,
        Marketing,
        SystemSubscriptions
    }

    public enum ExpenseStatus
    {
        Pending,
        Approved,
        Rejected
    }
}
