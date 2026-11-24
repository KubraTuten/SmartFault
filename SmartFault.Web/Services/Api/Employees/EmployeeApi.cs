using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (FaultApi/TeamApi ile aynı kalıp). */
public class EmployeeApi : IEmployeeApi
{
    private readonly HttpClient _http;
    private readonly ILogger<EmployeeApi> _logger;

    public EmployeeApi(HttpClient http, ILogger<EmployeeApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<PagedEmployeesApiModel?> GetAllAsync(string token, int page, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/employees?page={page}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Personel listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<PagedEmployeesApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Personel listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<List<UnlinkedEmployeeApiModel>?> GetUnlinkedAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/employees/unlinked");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Bağlantısız personel listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<List<UnlinkedEmployeeApiModel>>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Bağlantısız personel listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<EmployeeWriteResult> CreateAsync(string token, CreateEmployeeRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/employees")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Personel kaydedilemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<EmployeeWriteResult> EditAsync(string token, int id, EditEmployeeRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Put, $"api/employees/{id}")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Personel güncellenemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<EmployeeWriteResult> DeleteAsync(string token, int id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/employees/{id}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Personel kaldırılamadı; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                return EmployeeWriteResult.Ok(id);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return EmployeeWriteResult.NotFoundResult("Personel bulunamadı.");
            }

            _logger.LogError("Personel silme API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return EmployeeWriteResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Personel silme API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return EmployeeWriteResult.Fail(networkErrorMessage);
        }
    }

    // Create/Edit'in ortak yanıt okuma mantığı — FaultApi.SendWriteRequestAsync ile aynı kalıp.
    private async Task<EmployeeWriteResult> SendWriteRequestAsync(
        HttpRequestMessage request, string networkErrorMessage, CancellationToken ct)
    {
        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<EmployeeWriteResponseApiModel>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Personel yazma API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return EmployeeWriteResult.Fail(networkErrorMessage);
                }
                return EmployeeWriteResult.Ok(body.Id);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return EmployeeWriteResult.NotFoundResult("Personel bulunamadı.");
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("Personel yazma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return EmployeeWriteResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Personel yazma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return EmployeeWriteResult.Fail(networkErrorMessage);
        }
    }
}
