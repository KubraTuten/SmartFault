namespace SmartFault.Web.Services.Api;

// FaultWriteResult/OutageWriteResult ile aynı felsefe.
public class WorkOrderWriteResult
{
    public bool Success { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }
    public string? Id { get; private init; }
    public string? EmployeeName { get; private init; }

    public static WorkOrderWriteResult Ok(string id, string? employeeName = null) => new() { Success = true, Id = id, EmployeeName = employeeName };
    public static WorkOrderWriteResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    public static WorkOrderWriteResult NotFoundResult(string message) =>
        new() { Success = false, NotFound = true, ErrorMessage = message };
}
