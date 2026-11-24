using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (FaultApi/WorkOrderApi ile aynı kalıp). */
public class ReportsApi : IReportsApi
{
    private readonly HttpClient _http;
    private readonly ILogger<ReportsApi> _logger;

    public ReportsApi(HttpClient http, ILogger<ReportsApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public Task<FaultSummaryApiModel?> GetSummaryAsync(string token, DateTime? since = null, CancellationToken ct = default)
    {
        var url = "api/reports/summary" + (since is DateTime s ? $"?since={s:O}" : "");
        return GetAsync<FaultSummaryApiModel>(token, url, "Özet istatistikler", ct);
    }

    public Task<FaultTrendApiModel?> GetTrendByDayAsync(string token, int days, CancellationToken ct = default) =>
        GetAsync<FaultTrendApiModel>(token, $"api/reports/trend/daily?days={days}", "Günlük trend", ct);

    public Task<FaultTrendApiModel?> GetTrendByMonthAsync(string token, int months, CancellationToken ct = default) =>
        GetAsync<FaultTrendApiModel>(token, $"api/reports/trend/monthly?months={months}", "Aylık trend", ct);

    public Task<FaultCountsApiModel?> GetCountsByCategoryAsync(string token, DateTime? since = null, CancellationToken ct = default)
    {
        var url = "api/reports/counts/category" + (since is DateTime s ? $"?since={s:O}" : "");
        return GetAsync<FaultCountsApiModel>(token, url, "Kategori dağılımı", ct);
    }

    public Task<FaultCountsApiModel?> GetCountsByPriorityAsync(string token, DateTime? since = null, CancellationToken ct = default)
    {
        var url = "api/reports/counts/priority" + (since is DateTime s ? $"?since={s:O}" : "");
        return GetAsync<FaultCountsApiModel>(token, url, "Öncelik dağılımı", ct);
    }

    public Task<List<TeamPerformanceApiModel>?> GetTeamPerformanceAsync(string token, CancellationToken ct = default) =>
        GetAsync<List<TeamPerformanceApiModel>>(token, "api/reports/team-performance", "Ekip performansı", ct);

    public Task LogReportsExportAuditAsync(string token, string rangeLabel, string clientIp, CancellationToken ct = default) =>
        PostAuditAsync(token, "api/reports/export/audit", new { RangeLabel = rangeLabel }, clientIp,
            "Raporlar dışa aktarma denetim kaydı", ct);

    public Task LogDashboardExportAuditAsync(string token, string clientIp, CancellationToken ct = default) =>
        PostAuditAsync(token, "api/reports/dashboard-export/audit", null, clientIp,
            "Kontrol paneli dışa aktarma denetim kaydı", ct);

    // ExportAudit uçlarının ortak "gönder, hatayı logla ama fırlatma" mantığı —
    // CSV indirmesi ikincil bir kayıt adımına bağımlı kalmamalı.
    private async Task PostAuditAsync(string token, string url, object? body, string clientIp, string label, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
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
                _logger.LogError("{Label} API'sinden beklenmeyen durum kodu döndü: {StatusCode}", label, response.StatusCode);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "{Label} API'sine ulaşılamadı. BaseAddress={BaseAddress}", label, _http.BaseAddress);
        }
    }

    // Altı ucun ortak "gönder, JSON'u oku" mantığı — başarısızlıkta null döner,
    // Web tarafı sıfır/boş varsayılanlarla devam eder.
    private async Task<T?> GetAsync<T>(string token, string url, string label, CancellationToken ct) where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("{Label} API'sinden beklenmeyen durum kodu döndü: {StatusCode}", label, response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "{Label} API'sine ulaşılamadı. BaseAddress={BaseAddress}", label, _http.BaseAddress);
            return null;
        }
    }
}
