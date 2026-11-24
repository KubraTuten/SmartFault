namespace SmartFault.Api.Enums;

// DB'de metin olarak saklanır; Web'in aynı enum'uyla üye adları eşleşmeli.
public enum WorkOrderRejectionReason
{
    NotQualified,
    WrongTeam,
    ScheduleConflict,
    SafetyConcern,
    AccessDenied,
    Duplicate,
    Other
}
