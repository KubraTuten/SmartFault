namespace SmartFault.Web.Services.Api;

// FaultWriteResult ile aynı kalıp — ayrı sınıf, çünkü Id burada int (Employee.Id),
// FaultWriteResult'ta string (Fault.Id).
public class EmployeeWriteResult
{
    public bool Success { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }
    public int? Id { get; private init; }

    public static EmployeeWriteResult Ok(int id) => new() { Success = true, Id = id };
    public static EmployeeWriteResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    public static EmployeeWriteResult NotFoundResult(string message) =>
        new() { Success = false, NotFound = true, ErrorMessage = message };
}
