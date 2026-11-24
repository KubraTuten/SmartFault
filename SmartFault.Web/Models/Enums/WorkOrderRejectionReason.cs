namespace SmartFault.Web.Models.Enums;

// Reddetme yalnızca iş başlamadan (Assigned/Accepted) mümkün; yalnızca iç kullanım.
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
