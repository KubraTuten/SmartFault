using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// İş emri — "WorkOrders" tablosu.
public class WorkOrder
{
    public string Id { get; set; } = "";           // e.g. WO-9042
    public string FaultId { get; set; } = "";
    public Priority Priority { get; set; }

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string Team { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime CreatedOn { get; set; }
    public DateTime DueOn { get; set; }
    public WorkOrderStatus Status { get; set; }
    public string Notes { get; set; } = "";
    public List<string> Materials { get; set; } = new();

    public DateTime? AcceptedOn { get; set; }

    // ---- Beklemede (OnHold) ----
    public WorkOrderHoldReason? HoldReason { get; set; }
    public string? HoldNote { get; set; }
    public DateTime? OnHoldSince { get; set; }
    public WorkOrderStatus? PreHoldStatus { get; set; }

    // ---- Reddedildi (Rejected) ----
    public WorkOrderRejectionReason? RejectionReason { get; set; }
    public string? RejectionNote { get; set; }
    public DateTime? RejectedOn { get; set; }

    // Bu iş emrinde görev almış tüm ekipler (aktif + geçmiş).
    public List<WorkOrderAssignment> Assignments { get; set; } = new();
}
