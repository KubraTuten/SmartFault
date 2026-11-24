namespace SmartFault.Api.Enums;

// DB'de metin olarak saklanır; Web'in aynı enum'uyla üye adları eşleşmeli.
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
