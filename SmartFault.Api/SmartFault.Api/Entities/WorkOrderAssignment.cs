using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// Bir iş emrine görevlendirilen ekip; EndedOn == null => aktif, dolu =>
// kapanmış (satır silinmez, EndReason nedenini taşır).
public class WorkOrderAssignment
{
    public int Id { get; set; }

    public string WorkOrderId { get; set; } = "";
    public WorkOrder? WorkOrder { get; set; }

    public string Team { get; set; } = "";

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public AssignmentRole Role { get; set; }

    public DateTime AssignedOn { get; set; }

    public DateTime? EndedOn { get; set; }
    public AssignmentEndReason? EndReason { get; set; }
    public string? EndNote { get; set; }
}
