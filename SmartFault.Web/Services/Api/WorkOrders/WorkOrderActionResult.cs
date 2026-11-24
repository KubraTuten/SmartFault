namespace SmartFault.Web.Services.Api;

// Ortak sonuç; mesaj metni API'den gelir, Web olduğu gibi TempData'ya koyar.
public class WorkOrderActionResult
{
    public bool Success { get; private init; }
    public bool NotFound { get; private init; }

    // API'den 401 gelince set edilir; Operations akışları bunu hiç üretmez.
    public bool NoEmployee { get; private init; }

    public string? Message { get; private init; }

    public static WorkOrderActionResult Ok(string message) => new() { Success = true, Message = message };
    public static WorkOrderActionResult Fail(string message) => new() { Success = false, Message = message };
    public static WorkOrderActionResult NotFoundResult() => new() { Success = false, NotFound = true };
    public static WorkOrderActionResult NoEmployeeResult() => new() { Success = false, NoEmployee = true };
}
