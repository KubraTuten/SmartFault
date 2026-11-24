using SmartFault.Web.Models.Enums;
namespace SmartFault.Web.Models;

public class Employee
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    //  Team tablosuna FK oldu.
    public int TeamId { get; set; }
    public Team? Team { get; set; }

    public string RoleTitle { get; set; } = "";
    public string Phone { get; set; } = "";
    public EmployeeStatus Status { get; set; }
    public int ActiveOrders { get; set; }
    public int CompletedOrders { get; set; }
}
