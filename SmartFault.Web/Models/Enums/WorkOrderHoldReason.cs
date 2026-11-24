namespace SmartFault.Web.Models.Enums;

// Beklemede kalma sebebi; müşteriye de gösterilir, bu yüzden ifadeler müşteri diline uygun.
public enum WorkOrderHoldReason
{
    AwaitingMaterials,
    AwaitingTeam,
    AwaitingPermission,
    AwaitingAccess,
    ScopeOrTimeChanged,
    WeatherOrSafety,
    Other
}
