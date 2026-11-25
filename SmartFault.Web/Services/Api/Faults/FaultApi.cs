using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (OutageApi/TeamApi/NotificationApi ile aynı kalıp). */
public class FaultApi : IFaultApi
{
    private readonly HttpClient _http;
    private readonly ILogger<FaultApi> _logger;

    public FaultApi(HttpClient http, ILogger<FaultApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<List<FaultApiModel>?> GetAllAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/faults");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Arıza listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<List<FaultApiModel>>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Arıza listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<List<FaultApiModel>?> GetForMapAsync(
        string token, string? category, Priority? priority, FaultStatus? status, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(category))
        {
            query.Add($"category={Uri.EscapeDataString(category)}");
        }
        if (priority is Priority p)
        {
            query.Add($"priority={p}");
        }
        if (status is FaultStatus s)
        {
            query.Add($"status={s}");
        }

        var url = "api/faults/map" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Harita arıza listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<List<FaultApiModel>>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Harita arıza listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<PagedFaultsApiModel?> GetForOperationsAsync(
        string token, string? category, Priority? priority, FaultStatus? status, int page, CancellationToken ct = default)
    {
        var query = new List<string> { $"page={page}" };
        if (!string.IsNullOrWhiteSpace(category))
        {
            query.Add($"category={Uri.EscapeDataString(category)}");
        }
        if (priority is Priority p)
        {
            query.Add($"priority={p}");
        }
        if (status is FaultStatus s)
        {
            query.Add($"status={s}");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/faults/operations?" + string.Join("&", query));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Operations arıza listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<PagedFaultsApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Operations arıza listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<FaultLookupResult> GetByIdAsync(string token, string id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/faults/{Uri.EscapeDataString(id)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendLookupRequestAsync(request,
            "Arıza şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<FaultLookupResult> TrackAsync(string faultId, IReadOnlyList<string> candidates, string clientIp, CancellationToken ct = default)
    {
        var query = new List<string> { $"faultId={Uri.EscapeDataString(faultId)}" };
        query.AddRange(candidates.Select(c => $"candidate={Uri.EscapeDataString(c)}"));

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/faults/track?" + string.Join("&", query));
        AddClientIp(request, clientIp);

        return await SendLookupRequestAsync(request,
            "Arıza kaydı şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<FaultWriteResult> CreateAsync(string token, CreateFaultRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/faults")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Arıza kaydedilemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<FaultWriteResult> CreateGuestAsync(CreateFaultRequest request, string clientIp, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/faults/guest")
        {
            Content = JsonContent.Create(request)
        };
        AddClientIp(httpRequest, clientIp);

        return await SendWriteRequestAsync(httpRequest,
            "Arıza kaydedilemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<FaultWriteResult> EditAsync(string token, string id, EditFaultRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Put, $"api/faults/{Uri.EscapeDataString(id)}")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Arıza güncellenemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<FaultWriteResult> ResolveAsync(string token, string id, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/faults/{Uri.EscapeDataString(id)}/resolve");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Arıza güncellenemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<FaultWriteResult> AcceptAiAsync(string token, string id, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/faults/{Uri.EscapeDataString(id)}/accept-ai");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Arıza güncellenemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<FaultWriteResult> SubmitRatingAsync(
        string token, string id, SubmitRatingRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/faults/{Uri.EscapeDataString(id)}/rate")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Değerlendirmeniz kaydedilemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    // FaultPhotosController için — 404 ile "API'ye ulaşılamadı" burada ayırt
    // edilmez (ikisi de null); ağ hatası da aynı sonuca (kırık resim ikonu) düşer.
    public async Task<FaultPhotoAccessApiModel?> GetPhotoAccessAsync(string token, int photoId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/faultphotos/{photoId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != HttpStatusCode.NotFound)
                {
                    _logger.LogError("Fotoğraf yetki API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                }
                return null;
            }

            return await response.Content.ReadFromJsonAsync<FaultPhotoAccessApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Fotoğraf yetki API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    // WorkOrderApi.SendActionRequestAsync ile aynı kalıp — mesaj metni her
    // zaman API'den gelir, FaultWriteResponse'un mesajsız şekli burada yetmez.
    public async Task<WorkOrderActionResult> AssignTeamAsync(string token, string id, int teamId, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/faults/{Uri.EscapeDataString(id)}/assign-team")
        {
            Content = JsonContent.Create(new { TeamId = teamId })
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Ekip atanamadı; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(httpRequest, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<WorkOrderActionResponse>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Ekip atama API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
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
                _logger.LogError("Ekip atama API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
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
            _logger.LogError(ex, "Ekip atama API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return WorkOrderActionResult.Fail(networkErrorMessage);
        }
    }

    // API'deki rate limiting ve denetim kaydı son kullanıcı IP'sine göre çalışır.
    private static void AddClientIp(HttpRequestMessage request, string clientIp)
    {
        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }
    }

    // Create/CreateGuest/Edit/Resolve/AcceptAi/SubmitRating'in ortak "gönder, başarılıysa FaultWriteResponse'u,
    // değilse ProblemDetails.Detail'i oku" mantığı.
    private async Task<FaultWriteResult> SendWriteRequestAsync(
        HttpRequestMessage request, string networkErrorMessage, CancellationToken ct)
    {
        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<FaultWriteResponse>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Arıza oluşturma API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return FaultWriteResult.Fail(networkErrorMessage);
                }
                return FaultWriteResult.Ok(body.Id);
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError(
                    "Arıza yazma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return response.StatusCode switch
            {
                HttpStatusCode.NotFound => FaultWriteResult.NotFoundResult(message),
                HttpStatusCode.Conflict => FaultWriteResult.ConflictResult(message),
                _ => FaultWriteResult.Fail(message)
            };
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Arıza yazma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FaultWriteResult.Fail(networkErrorMessage);
        }
    }

    // GetByIdAsync ve TrackAsync'in ortak "gönder, 200 ise FaultApiModel'i, 404
    // ise NotFound, aksi hâlde ağ hatası" mantığı.
    private async Task<FaultLookupResult> SendLookupRequestAsync(
        HttpRequestMessage request, string networkErrorMessage, CancellationToken ct)
    {
        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var fault = await response.Content.ReadFromJsonAsync<FaultApiModel>(cancellationToken: ct);
                if (fault is null)
                {
                    _logger.LogError("Arıza API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return FaultLookupResult.Fail(networkErrorMessage);
                }
                return FaultLookupResult.Ok(fault);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return FaultLookupResult.NotFoundResult();
            }

            _logger.LogError("Arıza API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return FaultLookupResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Arıza API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FaultLookupResult.Fail(networkErrorMessage);
        }
    }
}
