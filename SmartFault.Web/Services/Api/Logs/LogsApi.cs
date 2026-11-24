using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (EmployeeApi/UserApi ile aynı kalıp). */
public class LogsApi : ILogsApi
{
    private readonly HttpClient _http;
    private readonly ILogger<LogsApi> _logger;

    public LogsApi(HttpClient http, ILogger<LogsApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<PagedLogsApiModel?> GetAllAsync(
        string token, string? module, bool? success, string? q, int page, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/logs?" + BuildQueryString(module, success, q, page));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Sistem kayıtları API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<PagedLogsApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Sistem kayıtları API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<List<LogEntrySummaryApiModel>?> GetExportAsync(
        string token, string? module, bool? success, string? q, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/logs/export?" + BuildQueryString(module, success, q, page: null));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Sistem kayıtları dışa aktarma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<List<LogEntrySummaryApiModel>>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Sistem kayıtları dışa aktarma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task LogExportAuditAsync(string token, int rowCount, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/logs/export/audit")
        {
            Content = JsonContent.Create(new { RowCount = rowCount })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        try
        {
            using var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Sistem kayıtları dışa aktarma denetim kaydı API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Sistem kayıtları dışa aktarma denetim kaydı API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
        }
    }

    private static string BuildQueryString(string? module, bool? success, string? q, int? page)
    {
        var query = new List<string>();
        if (page is int p)
        {
            query.Add($"page={p}");
        }
        if (!string.IsNullOrWhiteSpace(module))
        {
            query.Add($"module={Uri.EscapeDataString(module)}");
        }
        if (success is bool s)
        {
            query.Add($"success={s}");
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            query.Add($"q={Uri.EscapeDataString(q)}");
        }
        return string.Join("&", query);
    }
}
