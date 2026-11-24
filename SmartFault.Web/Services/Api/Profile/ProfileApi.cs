using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (FieldApi/EmployeeApi ile aynı kalıp). */
public class ProfileApi : IProfileApi
{
    private readonly HttpClient _http;
    private readonly ILogger<ProfileApi> _logger;

    public ProfileApi(HttpClient http, ILogger<ProfileApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<MyProfileResult> GetAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/profile");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Profil bilgileri şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<MyProfileApiModel>(cancellationToken: ct);
                if (body is null)
                {
                    _logger.LogError("Profil API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return MyProfileResult.Fail(networkErrorMessage);
                }
                return MyProfileResult.Ok(body);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return MyProfileResult.NotFoundResult();
            }

            _logger.LogError("Profil API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return MyProfileResult.Fail(networkErrorMessage);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Profil API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return MyProfileResult.Fail(networkErrorMessage);
        }
    }

    public async Task<ProfileWriteResult> EditAsync(string token, EditProfileRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Put, "api/profile")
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
                return ProfileWriteResult.Ok();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return ProfileWriteResult.NotFoundResult();
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("Profil yazma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return ProfileWriteResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Profil yazma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return ProfileWriteResult.Fail(networkErrorMessage);
        }
    }
}
