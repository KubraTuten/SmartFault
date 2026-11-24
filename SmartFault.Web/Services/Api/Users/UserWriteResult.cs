namespace SmartFault.Web.Services.Api;

// EmployeeWriteResult ile aynı kalıp — ayrı sınıf, domain farklı (AppUser.Id).
public class UserWriteResult
{
    public bool Success { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }
    public int? Id { get; private init; }

    public static UserWriteResult Ok(int id) => new() { Success = true, Id = id };
    public static UserWriteResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    public static UserWriteResult NotFoundResult(string message) =>
        new() { Success = false, NotFound = true, ErrorMessage = message };
}
