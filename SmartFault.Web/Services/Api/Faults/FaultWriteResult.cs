namespace SmartFault.Web.Services.Api;

// Create/Edit/Resolve/AcceptAi/SubmitRating ortak sonucu; NotFound yalnızca ikincisi/üçüncüsünde kullanılır.
public class FaultWriteResult
{
    public bool Success { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }
    public string? Id { get; private init; }

    // API 409: arıza kimliği başka bir kayıtta kullanılıyor; o kimliğin fotoğraf klasörü başkasına ait.
    public bool Conflict { get; private init; }

    public static FaultWriteResult Ok(string id) => new() { Success = true, Id = id };
    public static FaultWriteResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    public static FaultWriteResult ConflictResult(string message) =>
        new() { Success = false, Conflict = true, ErrorMessage = message };
    public static FaultWriteResult NotFoundResult(string message) =>
        new() { Success = false, NotFound = true, ErrorMessage = message };
}
