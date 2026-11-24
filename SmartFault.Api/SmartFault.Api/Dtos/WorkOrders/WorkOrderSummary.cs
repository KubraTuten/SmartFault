namespace SmartFault.Api.Dtos;

// Sol listenin bir satırı; Employee/Notes/Materials gibi ayrıntılar WorkOrderDetail'de.
public class WorkOrderListItem
{
    public string Id { get; set; } = "";
    public string Team { get; set; } = "";
    public string Location { get; set; } = "";
    public string Priority { get; set; } = "";
    public string Status { get; set; } = "";
}

// Seçili iş emrinin tam görünümü — sağ paneldeki her şey.
public class WorkOrderDetail
{
    public string Id { get; set; } = "";
    public string FaultId { get; set; } = "";
    public string Priority { get; set; } = "";

    public int? EmployeeId { get; set; }
    public string? EmployeeName { get; set; }

    public string Team { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime CreatedOn { get; set; }
    public DateTime DueOn { get; set; }
    public string Status { get; set; } = "";
    public string Notes { get; set; } = "";
    public List<string> Materials { get; set; } = new();

    public DateTime? AcceptedOn { get; set; }

    public string? HoldReason { get; set; }
    public string? HoldNote { get; set; }
    public DateTime? OnHoldSince { get; set; }
    public string? PreHoldStatus { get; set; }

    public string? RejectionReason { get; set; }
    public string? RejectionNote { get; set; }
    public DateTime? RejectedOn { get; set; }

    public List<WorkOrderAssignmentSummary> Assignments { get; set; } = new();
}

public class WorkOrderAssignmentSummary
{
    public int Id { get; set; }
    public string Team { get; set; } = "";
    public int? EmployeeId { get; set; }
    public string? EmployeeName { get; set; }
    public string Role { get; set; } = "";
    public DateTime AssignedOn { get; set; }
    public DateTime? EndedOn { get; set; }
    public string? EndReason { get; set; }
    public string? EndNote { get; set; }
}

public class WorkOrderNoteSummary
{
    public int Id { get; set; }
    public string AuthorName { get; set; } = "";
    public string Team { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedOn { get; set; }
}

// Devir/destek ekleme ve Create formu personel dropdown'larının ortak şekli.
public class EmployeeSummary
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string TeamName { get; set; } = "";
}

// GET /api/workorders/new'in "Arıza" dropdown'ındaki bir satır — Create formu
// bu 3 alandan fazlasını göstermiyor.
public class EligibleFaultSummary
{
    public string Id { get; set; } = "";
    public string? CategoryName { get; set; }
    public string Address { get; set; } = "";
}

// GET /api/workorders/new'in dış zarfı — uygun arıza ve personel listelerini
// tek gövdede birleştirir.
public class NewWorkOrderFormData
{
    public List<EligibleFaultSummary> Faults { get; set; } = new();
    public List<EmployeeSummary> Employees { get; set; } = new();
}

// Dashboard'ın aktif iş emirleri tablosu için ayrı, küçük bir şekil.
public class ActiveWorkOrderItem
{
    public string Id { get; set; } = "";
    public string FaultId { get; set; } = "";
    public string Team { get; set; } = "";
    public string Priority { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime DueOn { get; set; }
}

// GET /api/workorders'ın dış zarfı — liste, seçili iş emri detayı, notlar,
// personel listesi ve sayfalama bilgisini tek gövdede birleştirir.
public class WorkOrdersIndexResponse
{
    public List<WorkOrderListItem> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }

    public WorkOrderDetail? SelectedOrder { get; set; }
    public List<WorkOrderNoteSummary> SelectedNotes { get; set; } = new();
    public List<EmployeeSummary> Employees { get; set; } = new();
}
