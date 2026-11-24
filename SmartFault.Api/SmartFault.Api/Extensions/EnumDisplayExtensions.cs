using SmartFault.Api.Enums;

namespace SmartFault.Api.Extensions;

// Enum -> Türkçe metin eşlemeleri; yalnızca gerçekten ihtiyaç duyulanlar eklenir.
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
}
