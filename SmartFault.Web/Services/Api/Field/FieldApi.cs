using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (FieldWorkOrderApi ile aynı kalıp). */
public class FieldApi : IFieldApi
{
    private readonly HttpClient _http;
    private readonly ILogger<FieldApi> _logger;

    public FieldApi(HttpClient http, ILogger<FieldApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<FieldDashboardResult> GetDashboardAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/field/dashboard");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Kontrol paneli şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<FieldDashboardApiModel>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Field panel API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return FieldDashboardResult.Fail(networkErrorMessage);
                }
                return FieldDashboardResult.Ok(body);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return FieldDashboardResult.NoEmployeeResult();
            }

            _logger.LogError("Field panel API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return FieldDashboardResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Field panel API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FieldDashboardResult.Fail(networkErrorMessage);
        }
    }

    public async Task<FieldToggleResult> ToggleAvailabilityAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/field/toggle-availability");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Uygunluk durumu değiştirilemedi. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                return FieldToggleResult.Ok();
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return FieldToggleResult.NoEmployeeResult();
            }

            _logger.LogError("Uygunluk değiştirme API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return FieldToggleResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Uygunluk değiştirme API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FieldToggleResult.Fail(networkErrorMessage);
        }
    }

    public async Task<FieldMapResult> GetMapAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/field/map");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Harita arızaları şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<FieldMapApiModel>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Field harita API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return FieldMapResult.Fail(networkErrorMessage);
                }
                return FieldMapResult.Ok(body);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return FieldMapResult.NoEmployeeResult();
            }

            _logger.LogError("Field harita API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return FieldMapResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Field harita API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FieldMapResult.Fail(networkErrorMessage);
        }
    }

    public async Task<FieldProfileResult> GetProfileAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/field/profile");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Profil bilgileri şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<FieldProfileApiModel>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Field profil API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return FieldProfileResult.Fail(networkErrorMessage);
                }
                return FieldProfileResult.Ok(body);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return FieldProfileResult.NoEmployeeResult();
            }

            _logger.LogError("Field profil API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return FieldProfileResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Field profil API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FieldProfileResult.Fail(networkErrorMessage);
        }
    }

    public async Task<FieldProfileWriteResult> EditProfileAsync(string token, EditFieldProfileRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Put, "api/field/profile")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Profil güncellenemedi. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(httpRequest, ct);

            if (response.IsSuccessStatusCode)
            {
                return FieldProfileWriteResult.Ok();
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return FieldProfileWriteResult.NoEmployeeResult();
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("Field profil yazma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return FieldProfileWriteResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Field profil yazma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return FieldProfileWriteResult.Fail(networkErrorMessage);
        }
    }
}
