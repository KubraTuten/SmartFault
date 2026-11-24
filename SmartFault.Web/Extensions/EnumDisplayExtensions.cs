using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Extensions;

// UI helpers that map enums to the CSS classes / labels in site.css.
public static class EnumDisplay
{
    public static string Label(this FaultStatus s) => s switch
    {
        FaultStatus.Reported => "Bildirildi",
        FaultStatus.Reviewed => "İncelendi",
        FaultStatus.Assigned => "Atandı",
        FaultStatus.OnTheWay => "Yolda",
        FaultStatus.InProgress => "Devam Ediyor",
        FaultStatus.Resolved => "Giderildi",
        _ => s.ToString()
    };
    public static string Label(this WorkOrderStatus s) => s switch
    {
        WorkOrderStatus.Created => "Oluşturuldu",
        WorkOrderStatus.Assigned => "Atandı",
        WorkOrderStatus.Accepted => "Kabul Edildi",
        WorkOrderStatus.TeamOnTheWay => "Ekip Yolda",
        WorkOrderStatus.InProgress => "Devam Ediyor",
        WorkOrderStatus.Completed => "Tamamlandı",
        WorkOrderStatus.Cancelled => "İptal Edildi",
        WorkOrderStatus.OnHold => "Beklemede",
        WorkOrderStatus.Rejected => "Reddedildi",
        _ => s.ToString()
    };
    // Bekleme sebebi hem sahada hem müşteri portalında gösterilir.
    public static string Label(this WorkOrderHoldReason r) => r switch
    {
        WorkOrderHoldReason.AwaitingMaterials => "Malzeme bekleniyor",
        WorkOrderHoldReason.AwaitingTeam => "Ek ekip bekleniyor",
        WorkOrderHoldReason.AwaitingPermission => "İzin bekleniyor",
        WorkOrderHoldReason.AwaitingAccess => "Saha erişimi bekleniyor",
        WorkOrderHoldReason.ScopeOrTimeChanged => "Kapsam veya program değişti",
        WorkOrderHoldReason.WeatherOrSafety => "Hava veya güvenlik koşulları",
        _ => "Diğer"
    };
    // Reddetme sebebi yalnızca iç kullanımdır; müşteriye gösterilmez.
    public static string Label(this WorkOrderRejectionReason r) => r switch
    {
        WorkOrderRejectionReason.NotQualified => "Ekip bu iş için uygun değil",
        WorkOrderRejectionReason.WrongTeam => "Bu bölge veya iş için yanlış ekip",
        WorkOrderRejectionReason.ScheduleConflict => "Program çakışması",
        WorkOrderRejectionReason.SafetyConcern => "Güvenlik endişesi",
        WorkOrderRejectionReason.AccessDenied => "Sahada erişim reddedildi",
        WorkOrderRejectionReason.Duplicate => "Başka bir işin tekrarı",
        _ => "Diğer"
    };
    public static string Label(this EmployeeStatus s) => s switch
    {
        EmployeeStatus.Available => "Müsait",
        EmployeeStatus.OnTask => "Görevde",
        EmployeeStatus.Offline => "Çevrimdışı",
        _ => s.ToString()
    };
    // Planlı kesinti rozeti; önceden view'lar kendi eşlemelerini yazıyordu ve birbirinden farklıydı.
    public static string Label(this OutageStatus s) => s switch
    {
        OutageStatus.Scheduled => "Planlandı",
        OutageStatus.InProgress => "Devam Ediyor",
        OutageStatus.Completed => "Tamamlandı",
        OutageStatus.Cancelled => "İptal Edildi",
        _ => s.ToString()
    };
    public static string Label(this Priority p) => p switch
    {
        Priority.Low => "Düşük",
        Priority.Medium => "Orta",
        Priority.High => "Yüksek",
        Priority.Critical => "Kritik",
        _ => p.ToString()
    };
    // Portal/rol adı kullanıcıya gösterilirken. Karşılaştırmalar (claim, portal
    // eşleşmesi) hâlâ Role.ToString() kullanır; bu yalnızca ekran metnidir.
    public static string Label(this Role r) => r switch
    {
        Role.Customer => "Müşteri",
        Role.Operations => "Operasyon",
        Role.Field => "Saha",
        _ => r.ToString()
    };
    public static string Css(this Priority p) => "prio-" + p switch
    {
        Priority.Low => "low", Priority.Medium => "med", Priority.High => "high", _ => "crit"
    };
    public static string Css(this FaultStatus s) => "st-" + s switch
    {
        FaultStatus.OnTheWay => "ontheway", FaultStatus.InProgress => "inprogress", _ => s.ToString().ToLowerInvariant()
    };
    public static string Css(this WorkOrderStatus s) => "st-" + s switch
    {
        WorkOrderStatus.TeamOnTheWay => "ontheway", WorkOrderStatus.InProgress => "inprogress", _ => s.ToString().ToLowerInvariant()
    };
    public static string Label(this AssignmentRole r) => r == AssignmentRole.Primary ? "Sorumlu" : "Destek";
    public static string Label(this AssignmentEndReason r) => r switch
    {
        AssignmentEndReason.Transferred => "Devredildi",
        AssignmentEndReason.Rejected => "Reddedildi",
        AssignmentEndReason.Removed => "Görevden alındı",
        AssignmentEndReason.WorkOrderCompleted => "İş emri tamamlandı",
        AssignmentEndReason.WorkOrderCancelled => "İş emri iptal edildi",
        _ => r.ToString()
    };
    public static string Css(this EmployeeStatus s) => "emp-" + s switch
    {
        EmployeeStatus.OnTask => "ontask", _ => s.ToString().ToLowerInvariant()
    };
    // Mevcut st-* sınıfları yeniden kullanılıyor; kesinti için yeni CSS gerekmiyor.
    public static string Css(this OutageStatus s) => s switch
    {
        OutageStatus.Scheduled => "st-reviewed",
        OutageStatus.InProgress => "st-inprogress",
        OutageStatus.Completed => "st-completed",
        _ => "st-cancelled"
    };
}
