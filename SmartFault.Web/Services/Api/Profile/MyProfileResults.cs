namespace SmartFault.Web.Services.Api;

// GET /api/profile için sonuç sarmalayıcı — "kullanıcı bulunamadı" durumunu ayırt eder.
public class MyProfileResult
{
    public MyProfileApiModel? Result { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static MyProfileResult Ok(MyProfileApiModel result) => new() { Result = result };
    public static MyProfileResult NotFoundResult() => new() { NotFound = true };
    public static MyProfileResult Fail(string message) => new() { ErrorMessage = message };
}

// PUT /api/profile için aynı kalıp — veri taşımaz, yalnızca sonucu.
public class ProfileWriteResult
{
    public bool Success { get; private init; }
    public bool NotFound { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static ProfileWriteResult Ok() => new() { Success = true };
    public static ProfileWriteResult NotFoundResult() => new() { NotFound = true };
    public static ProfileWriteResult Fail(string message) => new() { ErrorMessage = message };
}
