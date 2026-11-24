namespace SmartFault.Web.Services.Api;

// IOutageApi'deki AssignmentActionResult/OutageWriteResult ile aynı felsefe
// — basit Success/ErrorMessage + NotFound ayrımı.
public class NotificationOpenResult
{
    public bool Success { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }
    public string? TargetUrl { get; private init; }

    public static NotificationOpenResult Ok(string? targetUrl) => new() { Success = true, TargetUrl = targetUrl };
    public static NotificationOpenResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    public static NotificationOpenResult NotFoundResult() => new() { Success = false, NotFound = true };
}
