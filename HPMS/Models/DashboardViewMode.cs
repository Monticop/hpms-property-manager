using System;

namespace HPMS
{
    public class DashboardViewModel
    {
        public int TotalProperties { get; set; }
        public int OccupiedUnits { get; set; }
        public int VacantUnits { get; set; }
        public int PendingMaintenance { get; set; }
        public int PendingApprovals { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal OutstandingArrears { get; set; }
        public int TotalStaff { get; set; }
        public int OverdueRentals { get; set; }
        public decimal CompanyExpenses { get; set; }
        public decimal NetCompanyProfit { get; set; }
    }
}