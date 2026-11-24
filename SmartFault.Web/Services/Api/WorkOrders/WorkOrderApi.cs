using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (OutageApi/FaultApi ile aynı kalıp). */
public class WorkOrderApi : IWorkOrderApi
{
    private readonly HttpClient _http;
    private readonly ILogger<WorkOrderApi> _logger;

    public WorkOrderApi(HttpClient http, ILogger<WorkOrderApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<WorkOrdersIndexApiModel?> GetAllAsync(string token, string? selectedId, int page, CancellationToken ct = default)
    {
        var query = new List<string> { $"page={page}" };
        if (!string.IsNullOrWhiteSpace(selectedId))
        {
            query.Add($"id={Uri.EscapeDataString(selectedId)}");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/workorders?" + string.Join("&", query));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("İş emri listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<WorkOrdersIndexApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "İş emri listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<NewWorkOrderFormDataApiModel?> GetNewOrderDataAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/workorders/new");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Yeni iş emri formu API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<NewWorkOrderFormDataApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Yeni iş emri formu API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<WorkOrderWriteResult> CreateAsync(string token, CreateWorkOrderRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/workorders")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "İş emri oluşturulamadı; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(httpRequest, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<WorkOrderWriteResponse>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("İş emri oluşturma API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return WorkOrderWriteResult.Fail(networkErrorMessage);
                }
                return WorkOrderWriteResult.Ok(body.Id, body.EmployeeName);
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("İş emri oluşturma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return response.StatusCode == HttpStatusCode.NotFound
                ? WorkOrderWriteResult.NotFoundResult(message)
                : WorkOrderWriteResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "İş emri oluşturma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return WorkOrderWriteResult.Fail(networkErrorMessage);
        }
    }

    public Task<WorkOrderActionResult> AdvanceStatusAsync(string token, string id, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/{Uri.EscapeDataString(id)}/advance", ct);

    public Task<WorkOrderActionResult> CancelOrderAsync(string token, string id, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/{Uri.EscapeDataString(id)}/cancel", ct);

    public Task<WorkOrderActionResult> SyncFaultStatusAsync(string token, string id, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/{Uri.EscapeDataString(id)}/sync-fault", ct);

    public Task<WorkOrderActionResult> TransferTeamAsync(string token, string id, TransferTeamRequest request, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/{Uri.EscapeDataString(id)}/transfer", ct, request);

    public Task<WorkOrderActionResult> AddSupportingTeamAsync(string token, string id, AddSupportingTeamRequest request, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/{Uri.EscapeDataString(id)}/support", ct, request);

    public Task<WorkOrderActionResult> RemoveSupportingTeamAsync(string token, string id, int assignmentId, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/{Uri.EscapeDataString(id)}/support/{assignmentId}/remove", ct);

    public Task<WorkOrderActionResult> AddNoteAsync(string token, string id, string? note, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/{Uri.EscapeDataString(id)}/notes", ct, new AddWorkOrderNoteRequest { Note = note });

    public Task<WorkOrderActionResult> LogMaterialsAsync(string token, string id, string? materials, CancellationToken ct = default) =>
        SendActionRequestAsync(token, $"api/workorders/{Uri.EscapeDataString(id)}/materials", ct, new LogMaterialsRequest { Materials = materials });

    public async Task<List<ActiveWorkOrderItemApiModel>?> GetActiveAsync(string token, int take = 5, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/workorders/active?take={take}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Aktif iş emirleri API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<List<ActiveWorkOrderItemApiModel>>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Aktif iş emirleri API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    // Ortak yanıt okuma mantığı; requestBody verilirse JSON gövde, verilmezse boş POST.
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
                    _logger.LogError("İş emri eylem API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return WorkOrderActionResult.Fail(networkErrorMessage);
                }
                return WorkOrderActionResult.Ok(body.Message);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return WorkOrderActionResult.NotFoundResult();
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("İş emri eylem API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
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
            _logger.LogError(ex, "İş emri eylem API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return WorkOrderActionResult.Fail(networkErrorMessage);
        }
    }
}
