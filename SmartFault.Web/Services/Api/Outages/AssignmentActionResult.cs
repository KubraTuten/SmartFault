namespace SmartFault.Web.Services.Api;

// IOutageApi.AssignTeamAsync/EndAssignmentAsync sonucu — OutageWriteResult ile
// aynı felsefe: basit Success/ErrorMessage + NotFound ayrımı.
public class AssignmentActionResult
{
    public bool Success { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }
    public string? OutageId { get; private init; }
    public string? TeamName { get; private init; }

    public static AssignmentActionResult Ok(string outageId, string teamName) =>
        new() { Success = true, OutageId = outageId, TeamName = teamName };
    public static AssignmentActionResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    public static AssignmentActionResult NotFoundResult(string message) =>
        new() { Success = false, NotFound = true, ErrorMessage = message };
}
