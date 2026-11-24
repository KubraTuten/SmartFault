using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (OutageApi/TeamApi ile aynı kalıp). */
public class NotificationApi : INotificationApi
{
    private readonly HttpClient _http;
    private readonly ILogger<NotificationApi> _logger;

    public NotificationApi(HttpClient http, ILogger<NotificationApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<NotificationsApiModel?> GetAllAsync(string token, int limit, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/notifications?limit={limit}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Bildirim listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<NotificationsApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Bildirim listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<NotificationOpenResult> OpenAsync(string token, int id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/notifications/{id}/open");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Bildirim açılamadı; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<NotificationOpenResponse>(cancellationToken: ct);
                return NotificationOpenResult.Ok(body?.TargetUrl);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return NotificationOpenResult.NotFoundResult();
            }

            _logger.LogError(
                "Bildirim açma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return NotificationOpenResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Bildirim açma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return NotificationOpenResult.Fail(networkErrorMessage);
        }
    }
}
