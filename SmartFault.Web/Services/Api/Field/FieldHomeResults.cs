namespace SmartFault.Web.Services.Api;

// FieldWorkOrdersIndexResult ile aynı kalıp: "personel bulunamadı -> Login'e
// yönlendir" davranışını korumak için NoEmployee bayrağı taşır.
public class FieldDashboardResult
{
    public FieldDashboardApiModel? Result { get; private init; }
    public bool NoEmployee { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static FieldDashboardResult Ok(FieldDashboardApiModel result) => new() { Result = result };
    public static FieldDashboardResult NoEmployeeResult() => new() { NoEmployee = true };
    public static FieldDashboardResult Fail(string message) => new() { ErrorMessage = message };
}

// GET /api/field/map için aynı kalıp.
public class FieldMapResult
{
    public FieldMapApiModel? Result { get; private init; }
    public bool NoEmployee { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static FieldMapResult Ok(FieldMapApiModel result) => new() { Result = result };
    public static FieldMapResult NoEmployeeResult() => new() { NoEmployee = true };
    public static FieldMapResult Fail(string message) => new() { ErrorMessage = message };
}

// POST /api/field/toggle-availability için aynı kalıp — veri taşımaz, yalnızca sonucu.
public class FieldToggleResult
{
    public bool Success { get; private init; }
    public bool NoEmployee { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static FieldToggleResult Ok() => new() { Success = true };
    public static FieldToggleResult NoEmployeeResult() => new() { NoEmployee = true };
    public static FieldToggleResult Fail(string message) => new() { ErrorMessage = message };
}

// GET /api/field/profile için aynı kalıp.
public class FieldProfileResult
{
    public FieldProfileApiModel? Result { get; private init; }
    public bool NoEmployee { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static FieldProfileResult Ok(FieldProfileApiModel result) => new() { Result = result };
    public static FieldProfileResult NoEmployeeResult() => new() { NoEmployee = true };
    public static FieldProfileResult Fail(string message) => new() { ErrorMessage = message };
}

// PUT /api/field/profile için aynı kalıp — veri taşımaz, yalnızca sonucu.
public class FieldProfileWriteResult
{
    public bool Success { get; private init; }
    public bool NoEmployee { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static FieldProfileWriteResult Ok() => new() { Success = true };
    public static FieldProfileWriteResult NoEmployeeResult() => new() { NoEmployee = true };
    public static FieldProfileWriteResult Fail(string message) => new() { ErrorMessage = message };
}
