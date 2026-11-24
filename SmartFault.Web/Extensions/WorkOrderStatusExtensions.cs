using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Extensions;


// Bir work order durumunun, bağlı olduğu arıza için ne anlama geldiğini tanımlayan  yer.

public static class WorkOrderStatusExtensions
{
    public static FaultStatus ToFaultStatus(this WorkOrderStatus status) => status switch
    {
        WorkOrderStatus.Created or WorkOrderStatus.Assigned => FaultStatus.Assigned,
        WorkOrderStatus.Accepted => FaultStatus.Assigned,
        WorkOrderStatus.TeamOnTheWay => FaultStatus.OnTheWay,
        WorkOrderStatus.InProgress => FaultStatus.InProgress,
        WorkOrderStatus.Completed => FaultStatus.Resolved,
        // Reddedilen iş emri arızayı yeniden görevlendirilmek üzere serbest bırakır.
        WorkOrderStatus.Rejected => FaultStatus.Reviewed,
        _ => FaultStatus.Assigned
    };

    // İş emri hâlâ açık mı? "Aktif iş" sayımlarının tek tanımı.
    // OnHold bilerek açık sayılır: iş bekliyor ama hâlâ ekibin sorumluluğunda.
    public static bool IsOpen(this WorkOrderStatus status)
        => status is not (WorkOrderStatus.Completed or WorkOrderStatus.Cancelled or WorkOrderStatus.Rejected);

    // Reddedilen/iptal edilen iş emri arızayı bloke etmemeli; aksi halde ikinci iş emri açılamazdı.
    public static bool OccupiesFault(this WorkOrderStatus status)
        => status is not (WorkOrderStatus.Cancelled or WorkOrderStatus.Rejected);

    // İleri merdiven: Accepted -> TeamOnTheWay -> InProgress -> Completed; diğer durumlar dışarıda.
    public static bool CanAdvance(this WorkOrderStatus status)
        => status is WorkOrderStatus.Created or WorkOrderStatus.Assigned
            or WorkOrderStatus.Accepted or WorkOrderStatus.TeamOnTheWay
            or WorkOrderStatus.InProgress;
}
