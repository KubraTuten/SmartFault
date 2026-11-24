namespace SmartFault.Web.Models.Enums;

// Görevlendirmenin kapanma sebebi; satır silinmez, sebep geçmişte okunabilir kalır.
public enum AssignmentEndReason
{
    Transferred,
    Rejected,
    Removed,
    WorkOrderCompleted,
    WorkOrderCancelled
}
