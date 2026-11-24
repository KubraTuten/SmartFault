using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (CategoryApi ile aynı kalıp). */
public class OutageApi : IOutageApi
{
    private readonly HttpClient _http;
    private readonly ILogger<OutageApi> _logger;

    public OutageApi(HttpClient http, ILogger<OutageApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IReadOnlyList<OutageApiModel>?> GetAllAsync(CancellationToken ct = default)
    {
        try
        {
            var outages = await _http.GetFromJsonAsync<List<OutageApiModel>>("api/outages", ct);
            return outages ?? new List<OutageApiModel>();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Kesinti listesi SmartFault.Api'den alinamadi. BaseAddress={BaseAddress}",
                _http.BaseAddress);
            return null;
        }
    }

    public async Task<PagedOutagesApiModel?> GetForOperationsAsync(
        string token, string? q, OutageStatus? status, int page, CancellationToken ct = default)
    {
        var query = new List<string> { $"page={page}" };
        if (!string.IsNullOrWhiteSpace(q))
        {
            query.Add($"q={Uri.EscapeDataString(q)}");
        }
        if (status is OutageStatus selected)
        {
            query.Add($"status={selected}");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/outages/operations?" + string.Join("&", query));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Operations kesinti listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<PagedOutagesApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Operations kesinti listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}",
                _http.BaseAddress);
            return null;
        }
    }

    public async Task<OutageWriteResult> CreateAsync(
        string token, string area, DateTime startsOn, DateTime endsOn,
        string publicDescription, string? internalNote, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/outages")
        {
            Content = JsonContent.Create(new
            {
                Area = area,
                StartsOn = startsOn,
                EndsOn = endsOn,
                PublicDescription = publicDescription,
                InternalNote = internalNote
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(request,
            "Kesinti oluşturulamadı; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<OutageWriteResult> EditAsync(
        string token, string id, string area, DateTime startsOn, DateTime endsOn,
        string publicDescription, string? internalNote, OutageStatus status, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"api/outages/{Uri.EscapeDataString(id)}")
        {
            Content = JsonContent.Create(new
            {
                Area = area,
                StartsOn = startsOn,
                EndsOn = endsOn,
                PublicDescription = publicDescription,
                InternalNote = internalNote,
                Status = status.ToString()
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(request,
            "Kesinti güncellenemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<OutageWriteResult> CancelAsync(string token, string id, string reason, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/outages/{Uri.EscapeDataString(id)}/cancel")
        {
            Content = JsonContent.Create(new { Reason = reason })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(request,
            "Kesinti iptal edilemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<OutageWriteResult> DeleteAsync(string token, string id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/outages/{Uri.EscapeDataString(id)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(request,
            "Kesinti silinemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<AssignmentActionResult> AssignTeamAsync(
        string token, string outageId, int teamId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/outages/{Uri.EscapeDataString(outageId)}/assign-team")
        {
            Content = JsonContent.Create(new { TeamId = teamId })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendAssignmentRequestAsync(request,
            "Ekip atanamadı; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<AssignmentActionResult> EndAssignmentAsync(
        string token, int assignmentId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/outage-assignments/{assignmentId}/end");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendAssignmentRequestAsync(request,
            "Atama kapatılamadı; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<FieldAssignmentsApiModel?> GetForFieldAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/outages/field");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Field kesinti listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<FieldAssignmentsApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Field kesinti listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}",
                _http.BaseAddress);
            return null;
        }
    }

    public async Task<AssignmentActionResult> CompleteAssignmentAsync(
        string token, int assignmentId, string? note, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/outage-assignments/{assignmentId}/complete")
        {
            Content = JsonContent.Create(new { Note = note })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendAssignmentRequestAsync(request,
            "İşiniz tamamlandı olarak işaretlenemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    // AssignTeam ve EndAssignment'ın ortak yanıt okuma mantığı.
    private async Task<AssignmentActionResult> SendAssignmentRequestAsync(
        HttpRequestMessage request, string networkErrorMessage, CancellationToken ct)
    {
        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<AssignmentActionResponse>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Atama API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return AssignmentActionResult.Fail(networkErrorMessage);
                }
                return AssignmentActionResult.Ok(body.OutageId, body.TeamName);
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError(
                    "Atama API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return response.StatusCode == System.Net.HttpStatusCode.NotFound
                ? AssignmentActionResult.NotFoundResult(message)
                : AssignmentActionResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Atama API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return AssignmentActionResult.Fail(networkErrorMessage);
        }
    }

    // Create ve Edit'in ortak "gönder, başarılıysa OutageWriteResponse'u,
    // değilse ProblemDetails.Detail'i oku" mantığı — kod tekrarını önler.
    private async Task<OutageWriteResult> SendWriteRequestAsync(
        HttpRequestMessage request, string networkErrorMessage, CancellationToken ct)
    {
        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<OutageWriteResponse>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Kesinti yazma API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return OutageWriteResult.Fail(networkErrorMessage);
                }
                return OutageWriteResult.Ok(body.Id, body.Area);
            }

            // Doğrulama/iş kuralı hatalarında API'nin ProblemDetails.Detail'i
            // kullanıcıya görünen, spesifik mesajdır.
            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError(
                    "Kesinti yazma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return response.StatusCode == System.Net.HttpStatusCode.NotFound
                ? OutageWriteResult.NotFoundResult(message)
                : OutageWriteResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Kesinti yazma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return OutageWriteResult.Fail(networkErrorMessage);
        }
    }
}
