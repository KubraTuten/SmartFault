using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (EmployeeApi/FaultApi ile aynı kalıp). */
public class UserApi : IUserApi
{
    private readonly HttpClient _http;
    private readonly ILogger<UserApi> _logger;

    public UserApi(HttpClient http, ILogger<UserApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<PagedUsersApiModel?> GetAllAsync(
        string token, string? q, Role? role, bool? active, int page, CancellationToken ct = default)
    {
        var query = new List<string> { $"page={page}" };
        if (!string.IsNullOrWhiteSpace(q))
        {
            query.Add($"q={Uri.EscapeDataString(q)}");
        }
        if (role is Role r)
        {
            query.Add($"role={r}");
        }
        if (active is bool a)
        {
            query.Add($"active={a}");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/users?" + string.Join("&", query));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Kullanıcı listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<PagedUsersApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Kullanıcı listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }

    public async Task<UserWriteResult> EditAsync(string token, int id, EditUserRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Put, $"api/users/{id}")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Kullanıcı güncellenemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", id, ct);
    }

    public async Task<UserWriteResult> ToggleActiveAsync(string token, int id, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/users/{id}/toggle-active");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendWriteRequestAsync(httpRequest,
            "Kullanıcı durumu değiştirilemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", id, ct);
    }

    public async Task<UserWriteResult> DeleteAsync(string token, int id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/users/{id}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string networkErrorMessage = "Kullanıcı silinemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                return UserWriteResult.Ok(id);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return UserWriteResult.NotFoundResult("Kullanıcı bulunamadı.");
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("Kullanıcı silme API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return UserWriteResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Kullanıcı silme API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return UserWriteResult.Fail(networkErrorMessage);
        }
    }

    public async Task<AdminIssueResult> InviteAsync(
        string token, InviteUserRequest request, string clientIp, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/users/invite")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendIssueRequestAsync(httpRequest, clientIp,
            "Hesap oluşturulamadı; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<AdminIssueResult> ResendInvitationAsync(string token, int id, string clientIp, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/users/{id}/resend-invitation");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendIssueRequestAsync(httpRequest, clientIp,
            "Davet yeniden gönderilemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    public async Task<AdminIssueResult> SendPasswordResetAsync(
        string token, int id, bool emailConfigured, string clientIp, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"api/users/{id}/send-password-reset")
        {
            Content = JsonContent.Create(new { EmailConfigured = emailConfigured })
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await SendIssueRequestAsync(httpRequest, clientIp,
            "Şifre sıfırlama bağlantısı gönderilemedi; API'ye şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.", ct);
    }

    // Üç ucun ortak yanıt okuma mantığı.
    private async Task<AdminIssueResult> SendIssueRequestAsync(
        HttpRequestMessage request, string clientIp, string networkErrorMessage, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<AdminTokenIssuedResponseApiModel>(cancellationToken: ct);
                if (body is null || string.IsNullOrEmpty(body.Token))
                {
                    _logger.LogError("Davet/sıfırlama API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return AdminIssueResult.ServiceUnavailable();
                }
                return AdminIssueResult.Issued(body.Token, body.Email, body.Name, body.Purpose);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return AdminIssueResult.NotFoundResult();
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("Davet/sıfırlama API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return AdminIssueResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Davet/sıfırlama API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return AdminIssueResult.ServiceUnavailable();
        }
    }

    // Edit/ToggleActive'in ortak yanıt okuma mantığı — EmployeeApi ile aynı kalıp.
    private async Task<UserWriteResult> SendWriteRequestAsync(
        HttpRequestMessage request, string networkErrorMessage, int fallbackId, CancellationToken ct)
    {
        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<UserWriteResponseApiModel>(cancellationToken: ct);
                return UserWriteResult.Ok(body?.Id ?? fallbackId);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return UserWriteResult.NotFoundResult("Kullanıcı bulunamadı.");
            }

            var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
            var message = problem?.Detail;
            if (string.IsNullOrWhiteSpace(message))
            {
                _logger.LogError("Kullanıcı yazma API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                message = networkErrorMessage;
            }

            return UserWriteResult.Fail(message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Kullanıcı yazma API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return UserWriteResult.Fail(networkErrorMessage);
        }
    }
}
