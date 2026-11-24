using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Enum alanlar Web'in kendi enum'ları olarak taşınır; badge partial'ları bu tipleri bekler.
public class WorkOrderListItemApiModel
{
    public string Id { get; set; } = "";
    public string Team { get; set; } = "";
    public string Location { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Priority Priority { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderStatus Status { get; set; }
}

public class WorkOrderDetailApiModel
{
    public string Id { get; set; } = "";
    public string FaultId { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Priority Priority { get; set; }

    public int? EmployeeId { get; set; }
    public string? EmployeeName { get; set; }

    public string Team { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime CreatedOn { get; set; }
    public DateTime DueOn { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderStatus Status { get; set; }

    public string Notes { get; set; } = "";
    public List<string> Materials { get; set; } = new();

    public DateTime? AcceptedOn { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderHoldReason? HoldReason { get; set; }
    public string? HoldNote { get; set; }
    public DateTime? OnHoldSince { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderStatus? PreHoldStatus { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderRejectionReason? RejectionReason { get; set; }
    public string? RejectionNote { get; set; }
    public DateTime? RejectedOn { get; set; }

    public List<WorkOrderAssignmentApiModel> Assignments { get; set; } = new();
}

public class WorkOrderAssignmentApiModel
{
    public int Id { get; set; }
    public string Team { get; set; } = "";
    public int? EmployeeId { get; set; }
    public string? EmployeeName { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AssignmentRole Role { get; set; }

    public DateTime AssignedOn { get; set; }
    public DateTime? EndedOn { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AssignmentEndReason? EndReason { get; set; }
    public string? EndNote { get; set; }
}

public class WorkOrderNoteApiModel
{
    public int Id { get; set; }
    public string AuthorName { get; set; } = "";
    public string Team { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedOn { get; set; }
}

public class EmployeeApiModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string TeamName { get; set; } = "";
}

// GET /api/workorders/new'in "Arıza" dropdown satırı.
public class EligibleFaultApiModel
{
    public string Id { get; set; } = "";
    public string? CategoryName { get; set; }
    public string Address { get; set; } = "";
}

// GET /api/workorders/new yanıtının dış zarfı.
public class NewWorkOrderFormDataApiModel
{
    public List<EligibleFaultApiModel> Faults { get; set; } = new();
    public List<EmployeeApiModel> Employees { get; set; } = new();
}

// GET /api/workorders yanıtının dış zarfı.
public class WorkOrdersIndexApiModel
{
    public List<WorkOrderListItemApiModel> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }

    public WorkOrderDetailApiModel? SelectedOrder { get; set; }
    public List<WorkOrderNoteApiModel> SelectedNotes { get; set; } = new();
    public List<EmployeeApiModel> Employees { get; set; } = new();
}
