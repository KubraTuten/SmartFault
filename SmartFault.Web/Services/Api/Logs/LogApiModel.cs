namespace SmartFault.Web.Services.Api;

// GET /api/logs ve GET /api/logs/export yanıtındaki tek bir kayıt.
public class LogEntrySummaryApiModel
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = "";
    public string Module { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public bool Success { get; set; }
}

// GET /api/logs sayfalı yanıtı.
public class PagedLogsApiModel
{
    public List<LogEntrySummaryApiModel> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public List<string> Modules { get; set; } = new();
}
