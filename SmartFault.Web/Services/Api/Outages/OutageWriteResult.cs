namespace SmartFault.Web.Services.Api;

// Create/Edit sonucu; tüm hata türleri Web'de aynı sonuca çıkar: TempData["OutageError"] + Index'e dön.
public class OutageWriteResult
{
    public bool Success { get; private init; }

    // API 404 dönerse true; diğer tüm hatalar aynı TempData+yönlendirme yoluna gider.
    public bool NotFound { get; private init; }

    public string? ErrorMessage { get; private init; }
    public string? Id { get; private init; }
    public string? Area { get; private init; }

    public static OutageWriteResult Ok(string id, string area) => new() { Success = true, Id = id, Area = area };
    public static OutageWriteResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    public static OutageWriteResult NotFoundResult(string message) => new() { Success = false, NotFound = true, ErrorMessage = message };
}
