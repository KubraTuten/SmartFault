using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// Saha personeli. Status/ActiveOrders/CompletedOrders alanlarını EmployeeWorkloadService
// WorkOrder ile aynı SaveChanges içinde günceller.
public class Employee
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public int TeamId { get; set; }
    public Team? Team { get; set; }

    public string RoleTitle { get; set; } = "";
    public string Phone { get; set; } = "";

    public EmployeeStatus Status { get; set; }
    public int ActiveOrders { get; set; }
    public int CompletedOrders { get; set; }
}
