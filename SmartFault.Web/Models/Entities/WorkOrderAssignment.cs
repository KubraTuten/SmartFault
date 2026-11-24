using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Models;

// İş emrine görevlendirilen ekip; kayıt olduğu için birden fazla ekip çalışabilir, devir/destek ayrılır.
// WorkOrder.Team/EmployeeId "şu anki Primary"yi yansıtır ve bu tabloyla senkron tutulur.
public class WorkOrderAssignment
{
    public int Id { get; set; }

    public string WorkOrderId { get; set; } = "";
    public WorkOrder? WorkOrder { get; set; }

    // Atama anındaki ekip adının anlık kaydı; personel sonradan ekip değiştirse de kalıcı.
    public string Team { get; set; } = "";

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public AssignmentRole Role { get; set; }

    public DateTime AssignedOn { get; set; }

    public DateTime? EndedOn { get; set; }
    public AssignmentEndReason? EndReason { get; set; }
    public string? EndNote { get; set; }
}
