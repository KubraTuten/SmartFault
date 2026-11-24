namespace SmartFault.Api.Dtos;

// Tek bir denetim kaydı; `User` navigation'ı UserName'e düzleştirilmiş.
public class LogEntrySummary
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = "";
    public string Module { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public bool Success { get; set; }
}

// Sayfalı yanıt; filtre açılır kutusu için Modules listesi de birlikte taşınır.
public class PagedLogsResponse
{
    public List<LogEntrySummary> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public List<string> Modules { get; set; } = new();
}
