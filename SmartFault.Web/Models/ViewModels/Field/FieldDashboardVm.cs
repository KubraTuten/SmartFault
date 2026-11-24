using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Field;

// Field portal dashboard (Areas/Field/Home/Index). CriticalAlert/Tasks entity
// değil, API'den gelen düz modeller.
public class FieldDashboardVm
{
    public string EmployeeName { get; set; } = "";
    public string Team { get; set; } = "";
    public bool Available { get; set; }
    public FieldDashboardTaskItemApiModel? CriticalAlert { get; set; }
    public List<FieldDashboardTaskItemApiModel> Tasks { get; set; } = new();
    public int CompletedTotal { get; set; }
}
