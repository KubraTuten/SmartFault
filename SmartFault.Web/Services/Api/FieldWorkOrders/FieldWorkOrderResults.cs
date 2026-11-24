namespace SmartFault.Web.Services.Api;

// "API'ye ulaşılamadı" ile "bağlı Employee kaydı yok" (NoEmployee) ayrı tutulur;
// yalnızca ikincisi Login'e yönlendirir.
public class FieldWorkOrdersIndexResult
{
    public FieldWorkOrdersIndexApiModel? Result { get; private init; }
    public bool NoEmployee { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static FieldWorkOrdersIndexResult Ok(FieldWorkOrdersIndexApiModel result) => new() { Result = result };
    public static FieldWorkOrdersIndexResult NoEmployeeResult() => new() { NoEmployee = true };
    public static FieldWorkOrdersIndexResult Fail(string message) => new() { ErrorMessage = message };
}

public class PagedFieldWorkOrdersResult
{
    public PagedFieldWorkOrdersApiModel? Result { get; private init; }
    public bool NoEmployee { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static PagedFieldWorkOrdersResult Ok(PagedFieldWorkOrdersApiModel result) => new() { Result = result };
    public static PagedFieldWorkOrdersResult NoEmployeeResult() => new() { NoEmployee = true };
    public static PagedFieldWorkOrdersResult Fail(string message) => new() { ErrorMessage = message };
}

// Details ayrıca "bulunamadı" (404) durumunu da ayırt eder.
public class FieldTaskDetailResult
{
    public FieldTaskDetailApiModel? Detail { get; private init; }
    public bool NotFound { get; private init; }
    public bool NoEmployee { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static FieldTaskDetailResult Ok(FieldTaskDetailApiModel detail) => new() { Detail = detail };
    public static FieldTaskDetailResult NotFoundResult() => new() { NotFound = true };
    public static FieldTaskDetailResult NoEmployeeResult() => new() { NoEmployee = true };
    public static FieldTaskDetailResult Fail(string message) => new() { ErrorMessage = message };
}
