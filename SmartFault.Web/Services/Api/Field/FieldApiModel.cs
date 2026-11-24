using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Field dashboard görev satırı; Priority/Status Web enum'larına çevrilir.
public class FieldDashboardTaskItemApiModel
{
    public string Id { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime DueOn { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Priority Priority { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderStatus Status { get; set; }
}

// GET /api/field/dashboard yanıtının tamamı.
public class FieldDashboardApiModel
{
    public string EmployeeName { get; set; } = "";
    public string Team { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EmployeeStatus Status { get; set; }

    public List<FieldDashboardTaskItemApiModel> Tasks { get; set; } = new();
}

// GET /api/field/map yanıtının dış zarfı.
public class FieldMapApiModel
{
    public string TeamName { get; set; } = "";
    public List<FaultApiModel> Faults { get; set; } = new();
}

// GET /api/field/profile yanıtı — Status Web enum'una çevrilir.
public class FieldProfileApiModel
{
    public string Name { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string? Team { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EmployeeStatus Status { get; set; }

    public string Phone { get; set; } = "";
    public int ActiveOrders { get; set; }
    public int CompletedOrders { get; set; }
}

// PUT /api/field/profile isteği.
public class EditFieldProfileRequest
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
}
