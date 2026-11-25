using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (WorkOrderApi/FaultApi ile aynı kalıp). */
public class FieldWorkOrderApi : IFieldWorkOrderApi
{
    private readonly HttpClient _http;
    private readonly ILogger<FieldWorkOrderApi> _logger;

    public FieldWorkOrderApi(HttpClient http, ILogger<FieldWorkOrderApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<FieldWorkOrdersIndexResult> GetAllAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/workorders/field");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Görevler şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<FieldWorkOrdersIndexApiModel>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Field iş emri listesi API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return FieldWorkOrdersIndexResult.Fail(networkErrorMessage);
                }
                return FieldWorkOrdersIndexResult.Ok(body);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return FieldWorkOrdersIndexResult.NoEmployeeResult();
            }

            _logger.LogError("Field iş emri listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return FieldWorkOrdersIndexResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Field iş emri listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FieldWorkOrdersIndexResult.Fail(networkErrorMessage);
        }
    }

    public async Task<PagedFieldWorkOrdersResult> GetCompletedAsync(string token, int page, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/workorders/field/completed?page={page}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Tamamlanan görevler şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<PagedFieldWorkOrdersApiModel>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Tamamlanan görevler API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return PagedFieldWorkOrdersResult.Fail(networkErrorMessage);
                }
                return PagedFieldWorkOrdersResult.Ok(body);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return PagedFieldWorkOrdersResult.NoEmployeeResult();
            }

            _logger.LogError("Tamamlanan görevler API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return PagedFieldWorkOrdersResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Tamamlanan görevler API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return PagedFieldWorkOrdersResult.Fail(networkErrorMessage);
        }
    }

    public async Task<FieldTaskDetailResult> GetDetailsAsync(string token, string id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/workorders/field/{Uri.EscapeDataString(id)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Görev şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<FieldTaskDetailApiModel>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Görev detayı API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return FieldTaskDetailResult.Fail(networkErrorMessage);
                }
                return FieldTaskDetailResult.Ok(body);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return FieldTaskDetailResult.NoEmployeeResult();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return FieldTaskDetailResult.NotFoundResult();
            }

            _logger.LogError("Görev detayı API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return FieldTaskDetailResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Görev detayı API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FieldTaskDetailResult.Fail(networkErrorMessage);
        }
    }

    public Task<WorkOrderActionResult> AcceptAsync(string token, string id, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/field/{Uri.EscapeDataString(id)}/accept", ct);

    public Task<WorkOrderActionResult> RejectAsync(string token, string id, WorkOrderRejectionReason reason, string? note, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/field/{Uri.EscapeDataString(id)}/reject", ct,
            new RejectWorkOrderRequest { Reason = reason, Note = note });

    public Task<WorkOrderActionResult> HoldAsync(string token, string id, WorkOrderHoldReason reason, string? note, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/field/{Uri.EscapeDataString(id)}/hold", ct,
            new HoldWorkOrderRequest { Reason = reason, Note = note });

    public Task<WorkOrderActionResult> ResumeAsync(string token, string id, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/field/{Uri.EscapeDataString(id)}/resume", ct);

    public Task<WorkOrderActionResult> AdvanceStatusAsync(string token, string id, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/field/{Uri.EscapeDataString(id)}/advance", ct);

    public Task<WorkOrderActionResult> AddMaterialAsync(string token, string id, string? material, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/field/{Uri.EscapeDataString(id)}/materials", ct,
            new AddMaterialRequest { Material = material });

    public Task<WorkOrderActionResult> SaveNoteAsync(string token, string id, string? note, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/field/{Uri.EscapeDataString(id)}/notes", ct,
            new AddWorkOrderNoteRequest { Note = note });

    public Task<WorkOrderActionResult> AddPhotosAsync(string token, string id, IReadOnlyList<string> photoUrls, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/field/{Uri.EscapeDataString(id)}/photos", ct,
            new { PhotoUrls = photoUrls });

    // Ortak yanıt okuma mantığı; 401 burada ayrı bir NoEmployee sonucuna okunur.
    private async Task<WorkOrderActionResult> SendActionRequestAsync(string token, string url, CancellationToken ct, object? requestBody = null)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (requestBody != null)
        {
            httpRequest.Content = JsonContent.Create(requestBody);
        }

        const string networkErrorMessage = "İşlem şu anda tamamlanamıyor; API'ye ulaşılamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(httpRequest, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<WorkOrderActionResponse>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Görev eylemi API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return WorkOrderActionResult.Fail(networkErrorMessage);
                }
                return WorkOrderActionResult.Ok(body.Message);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return WorkOrderActionResult.NoEmployeeResult();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return WorkOrderActionResult.NotFoundResult();
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("Görev eylemi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return WorkOrderActionResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Görev eylemi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return WorkOrderActionResult.Fail(networkErrorMessage);
        }
    }
}
