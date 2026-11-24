using SmartFault.Web.Models.Enums;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Field;

// Field portal task detail (Areas/Field/Tasks/Details) — a work order plus
// its fault. Entity yerine API'den gelen WorkOrderDetailApiModel/FaultApiModel taşınır.
public class TaskDetailVm
{
    public WorkOrderDetailApiModel Order { get; set; } = new();
    public FaultApiModel Fault { get; set; } = new();

    // Oturum açan kullanıcının ekibinin bu iş emrindeki rolü. Destek ekibi
    // not/malzeme girebilir ama işi kabul edemez, reddedemez, tamamlayamaz —
    // view bu ayrımı buradan okur.
    public AssignmentRole MyRole { get; set; } = AssignmentRole.Primary;

    // Şu an bu işte çalışan tüm ekipler (sahip + destek).
    public List<WorkOrderAssignmentApiModel> ActiveAssignments { get; set; } = new();

    // İş emrine düşülen günlük notları (eskiden en yeniye).
    public List<WorkOrderNoteApiModel> Notes { get; set; } = new();

    public bool IsPrimary => MyRole == AssignmentRole.Primary;
}
