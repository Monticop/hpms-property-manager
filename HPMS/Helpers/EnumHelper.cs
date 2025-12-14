namespace HPMS.Helpers
{
    public static class EnumHelper
    {
        public static bool IsOccupied(string status)
        {
            return status?.ToLower() == "occupied" || status == UnitStatus.Occupied.ToString();
        }

        public static bool IsVacant(string status)
        {
            return status?.ToLower() == "vacant" || status == UnitStatus.Vacant.ToString();
        }

        public static bool IsPending(string status)
        {
            return status?.ToLower() == "pending" || status == WorkOrderStatus.Pending.ToString();
        }

        public static bool IsWaitingApproval(string status)
        {
            return status?.ToLower() == "waitingapproval" || status == WorkOrderStatus.WaitingApproval.ToString();
        }

        public static bool IsCompleted(string status)
        {
            return status?.ToLower() == "completed" || status == WorkOrderStatus.Completed.ToString();
        }

        public static bool IsOwnerSide(string expenseType)
        {
            return expenseType?.ToLower() == "ownerside" || expenseType == ExpenseType.OwnerSide.ToString();
        }

        public static bool IsCompanySide(string expenseType)
        {
            return expenseType?.ToLower() == "companyside" || expenseType == ExpenseType.CompanySide.ToString();
        }

        public static bool IsApproved(string status)
        {
            return status?.ToLower() == "approved" || status == ExpenseStatus.Approved.ToString();
        }
    }
}