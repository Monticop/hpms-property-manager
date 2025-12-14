namespace HPMS.Models
{
    public class DashboardFilter
    {
        public int? Year { get; set; } = DateTime.Now.Year;
        public int? Month { get; set; }
        public string? District { get; set; }
        public string? Region { get; set; }
        public int? PropertyId { get; set; }
        public string? Status { get; set; }
    }

    public class OccupancyFilter
    {
        public int? Year { get; set; } = DateTime.Now.Year;
        public int? Month { get; set; }
        public string? District { get; set; }
        public string? Region { get; set; }
        public int? PropertyId { get; set; }
        public string? UnitStatus { get; set; }
    }

    public class ReportFilter
    {
        public int? Year { get; set; } = DateTime.Now.Year;
        public int? Month { get; set; }
        public int? StartMonth { get; set; } = 1;
        public int? EndMonth { get; set; } = 12;
        public string? District { get; set; }
        public string? Region { get; set; }
        public int? PropertyId { get; set; }
        public string? ReportType { get; set; } = "Revenue";
        public string Format { get; set; } = "PDF";
    }

    public class OccupancyViewModel
    {
        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }
        public int VacantUnits { get; set; }
        public int MaintenanceUnits { get; set; }
        public decimal OccupancyRate { get; set; }
        public List<PropertyOccupancy> PropertiesOccupancy { get; set; } = new List<PropertyOccupancy>();
        public List<UnitDetail> UnitDetails { get; set; } = new List<UnitDetail>();
    }

    public class PropertyOccupancy
    {
        public int PropertyId { get; set; }
        public string PropertyName { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }
        public int VacantUnits { get; set; }
        public decimal OccupancyRate { get; set; }
    }

    public class UnitDetail
    {
        public int UnitId { get; set; }
        public string UnitCode { get; set; } = string.Empty;
        public string PropertyName { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public decimal Rent { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? TenantName { get; set; }
        public DateTime? OccupiedSince { get; set; }
    }
}
