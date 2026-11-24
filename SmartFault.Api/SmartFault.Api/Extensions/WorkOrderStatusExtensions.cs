using SmartFault.Api.Enums;

namespace SmartFault.Api.Extensions;

// Bir WorkOrder durumunun bağlı Fault için ne anlama geldiğini tanımlayan tek yer.
public static class WorkOrderStatusExtensions
{
    public static FaultStatus ToFaultStatus(this WorkOrderStatus status) => status switch
    {
        WorkOrderStatus.Created or WorkOrderStatus.Assigned => FaultStatus.Assigned,
        WorkOrderStatus.Accepted => FaultStatus.Assigned,
        WorkOrderStatus.TeamOnTheWay => FaultStatus.OnTheWay,
        WorkOrderStatus.InProgress => FaultStatus.InProgress,
        WorkOrderStatus.Completed => FaultStatus.Resolved,
        WorkOrderStatus.Rejected => FaultStatus.Reviewed,
        _ => FaultStatus.Assigned
    };

    // İş emri hâlâ açık mı? OnHold bilerek açık sayılır: iş ekibin sorumluluğunda.
    public static bool IsOpen(this WorkOrderStatus status)
        => status is not (WorkOrderStatus.Completed or WorkOrderStatus.Cancelled or WorkOrderStatus.Rejected);

    // Reddedilen/iptal edilen iş emri arızayı meşgul etmez.
    public static bool OccupiesFault(this WorkOrderStatus status)
        => status is not (WorkOrderStatus.Cancelled or WorkOrderStatus.Rejected);

    // İleri merdivende bir sonraki adıma geçilebilir mi?
    public static bool CanAdvance(this WorkOrderStatus status)
        => status is WorkOrderStatus.Created or WorkOrderStatus.Assigned
            or WorkOrderStatus.Accepted or WorkOrderStatus.TeamOnTheWay
            or WorkOrderStatus.InProgress;
}
