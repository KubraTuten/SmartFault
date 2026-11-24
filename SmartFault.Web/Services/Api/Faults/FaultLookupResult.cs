namespace SmartFault.Web.Services.Api;

// Tekil kayıt sorgusu olduğu için "bulunamadı" (404) ile "API'ye ulaşılamadı" ayrımı önemli.
public class FaultLookupResult
{
    public FaultApiModel? Fault { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static FaultLookupResult Ok(FaultApiModel fault) => new() { Fault = fault };
    public static FaultLookupResult NotFoundResult() => new() { NotFound = true };
    public static FaultLookupResult Fail(string message) => new() { ErrorMessage = message };
}
