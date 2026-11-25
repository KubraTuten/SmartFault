using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Tipli HttpClient. Dış çağrılar try/catch içinde; hata Error seviyesinde loglanır
// ve ServiceUnavailable döner, kararı çağıran controller verir.
public class AuthApi : IAuthApi
{
    private readonly HttpClient _http;
    private readonly ILogger<AuthApi> _logger;

    public AuthApi(HttpClient http, ILogger<AuthApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<LoginApiResult> LoginAsync(
        string portal, string email, string password, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/login")
        {
            Content = JsonContent.Create(new { Email = email, Password = password, Portal = portal })
        };

        // Gerçek son kullanıcı IP'si. Bu olmadan API'de görünen adres her
        // zaman Web sunucusunun kendi adresi olurdu (bkz. AuthController.ClientIp).
        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return LoginApiResult.InvalidCredentials();
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
                if (problem?.Code == "email_not_confirmed")
                {
                    return LoginApiResult.EmailNotConfirmed();
                }
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Giriş API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return LoginApiResult.ServiceUnavailable();
            }

            var body = await response.Content.ReadFromJsonAsync<LoginResponseApiModel>(cancellationToken: ct);

            if (string.IsNullOrEmpty(body?.Token))
            {
                _logger.LogError("Giriş API'si 200 döndü ama gövde boş/bozuktu.");
                return LoginApiResult.ServiceUnavailable();
            }

            return LoginApiResult.Success(body.Token);
        }
        // Kullanıcı sayfayı terk ettiyse bu bir hata değildir — yukarı bırakılır.
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Giriş API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return LoginApiResult.ServiceUnavailable();
        }
    }

    public async Task<SessionCheckOutcome> CheckSessionAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return SessionCheckOutcome.Invalid;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Oturum doğrulama API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return SessionCheckOutcome.Unavailable;
            }

            return SessionCheckOutcome.Valid;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Oturum doğrulama API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return SessionCheckOutcome.Unavailable;
        }
    }

    public async Task<RegisterApiResult> RegisterAsync(
        string name, string email, string phone, string password, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/register")
        {
            Content = JsonContent.Create(new { Name = name, Email = email, Phone = phone, Password = password })
        };

        // API'deki rate limiting son kullanıcı IP'sine göre çalışır.
        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        const string networkErrorMessage = "Hesap oluşturulamadı. Lütfen bilgilerinizi kontrol edip tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<RegisterResponseApiModel>(cancellationToken: ct);
                if (body is null || string.IsNullOrEmpty(body.Email) || (body.Created && string.IsNullOrEmpty(body.Token)))
                {
                    _logger.LogError("Kayıt API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return RegisterApiResult.ServiceUnavailable();
                }
                return body.Created
                    ? RegisterApiResult.Created(body.Token!, body.Email, body.Name ?? "")
                    : RegisterApiResult.AlreadyRegistered(body.Email, body.Name ?? "");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
                return RegisterApiResult.Fail(problem?.Detail ?? networkErrorMessage);
            }

            _logger.LogError("Kayıt API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return RegisterApiResult.ServiceUnavailable();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Kayıt API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return RegisterApiResult.ServiceUnavailable();
        }
    }

    public async Task<ChangePasswordApiResult> ChangePasswordAsync(
        string token, string currentPassword, string newPassword, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/change-password")
        {
            Content = JsonContent.Create(new { CurrentPassword = currentPassword, NewPassword = newPassword })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Gerçek son kullanıcı IP'si — Login ile AYNI gerekçe (bkz. LoginAsync).
        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        const string networkErrorMessage = "Şifre şu anda değiştirilemiyor. Lütfen daha sonra tekrar deneyin.";

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<LoginResponseApiModel>(cancellationToken: ct);
                if (string.IsNullOrEmpty(body?.Token))
                {
                    _logger.LogError("Şifre değiştirme API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                    return ChangePasswordApiResult.ServiceUnavailable();
                }
                return ChangePasswordApiResult.Success(body.Token);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return ChangePasswordApiResult.NotFoundResult();
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken: ct);
                return ChangePasswordApiResult.Fail(problem?.Detail ?? networkErrorMessage);
            }

            _logger.LogError("Şifre değiştirme API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            return ChangePasswordApiResult.ServiceUnavailable();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Şifre değiştirme API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return ChangePasswordApiResult.ServiceUnavailable();
        }
    }

    public async Task<ForgotPasswordApiResult> ForgotPasswordAsync(string email, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/forgot-password")
        {
            Content = JsonContent.Create(new { Email = email })
        };

        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Şifremi unuttum API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return ForgotPasswordApiResult.ServiceUnavailableResult();
            }

            var body = await response.Content.ReadFromJsonAsync<ForgotPasswordResponseApiModel>(cancellationToken: ct);
            if (body is null)
            {
                _logger.LogError("Şifremi unuttum API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                return ForgotPasswordApiResult.ServiceUnavailableResult();
            }

            if (body.Issued && !string.IsNullOrEmpty(body.Token) && !string.IsNullOrEmpty(body.Email) && !string.IsNullOrEmpty(body.Name))
            {
                var purpose = body.Purpose == nameof(AccountTokenPurpose.EmailConfirmation)
                    ? AccountTokenPurpose.EmailConfirmation
                    : AccountTokenPurpose.PasswordReset;
                return ForgotPasswordApiResult.IssuedResult(body.Token, body.Email, body.Name, purpose);
            }

            return ForgotPasswordApiResult.NotIssuedResult();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Şifremi unuttum API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return ForgotPasswordApiResult.ServiceUnavailableResult();
        }
    }

    public async Task<ValidateResetTokenApiResult> ValidateResetTokenAsync(
        string token, AccountTokenPurpose purpose, CancellationToken ct = default)
    {
        var url = $"api/auth/reset-token/validate?token={Uri.EscapeDataString(token)}&purpose={purpose}";

        try
        {
            using var response = await _http.GetAsync(url, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Token doğrulama API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return ValidateResetTokenApiResult.ServiceUnavailableResult();
            }

            var body = await response.Content.ReadFromJsonAsync<ValidateResetTokenResponseApiModel>(cancellationToken: ct);
            if (body is null)
            {
                _logger.LogError("Token doğrulama API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                return ValidateResetTokenApiResult.ServiceUnavailableResult();
            }

            return body.Valid
                ? ValidateResetTokenApiResult.ValidResult(body.DisplayName)
                : ValidateResetTokenApiResult.InvalidResult();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Token doğrulama API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return ValidateResetTokenApiResult.ServiceUnavailableResult();
        }
    }

    public async Task<SetPasswordApiResult> SetPasswordAsync(
        string token, AccountTokenPurpose purpose, string newPassword, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/set-password")
        {
            Content = JsonContent.Create(new { Token = token, Purpose = purpose.ToString(), NewPassword = newPassword })
        };

        // API'deki rate limiting son kullanıcı IP'sine göre çalışır.
        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Şifre belirleme API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return SetPasswordApiResult.ServiceUnavailableResult();
            }

            var body = await response.Content.ReadFromJsonAsync<SetPasswordResponseApiModel>(cancellationToken: ct);
            if (body is null)
            {
                _logger.LogError("Şifre belirleme API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                return SetPasswordApiResult.ServiceUnavailableResult();
            }

            if (body.Success)
            {
                return SetPasswordApiResult.SuccessResult();
            }

            if (body.Invalid)
            {
                return SetPasswordApiResult.InvalidResult();
            }

            return SetPasswordApiResult.PolicyViolationResult(body.DisplayName ?? "", body.ErrorMessage ?? "Şifre belirlenemedi.");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Şifre belirleme API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return SetPasswordApiResult.ServiceUnavailableResult();
        }
    }

    public async Task<ConfirmEmailOutcome> ConfirmEmailAsync(string token, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/confirm-email")
        {
            Content = JsonContent.Create(new { Token = token })
        };

        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("E-posta doğrulama API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return ConfirmEmailOutcome.ServiceUnavailable;
            }

            var body = await response.Content.ReadFromJsonAsync<ConfirmEmailResponseApiModel>(cancellationToken: ct);
            if (body is null)
            {
                _logger.LogError("E-posta doğrulama API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                return ConfirmEmailOutcome.ServiceUnavailable;
            }

            return body.Success ? ConfirmEmailOutcome.Confirmed : ConfirmEmailOutcome.Invalid;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "E-posta doğrulama API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return ConfirmEmailOutcome.ServiceUnavailable;
        }
    }

    public async Task<ForgotPasswordApiResult> ResendConfirmationAsync(string email, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/resend-confirmation")
        {
            Content = JsonContent.Create(new { Email = email })
        };

        if (!string.IsNullOrEmpty(clientIp))
        {
            request.Headers.TryAddWithoutValidation("X-Client-Ip", clientIp);
        }

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Doğrulama bağlantısı yeniden gönderme API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return ForgotPasswordApiResult.ServiceUnavailableResult();
            }

            // Yanıt gövdesi şifremi unuttum ile aynı biçimde (Issued/Token/Email/Name).
            var body = await response.Content.ReadFromJsonAsync<ForgotPasswordResponseApiModel>(cancellationToken: ct);
            if (body is null)
            {
                _logger.LogError("Doğrulama bağlantısı yeniden gönderme API'si başarılı durum kodu döndü ama gövde boş/bozuktu.");
                return ForgotPasswordApiResult.ServiceUnavailableResult();
            }

            if (body.Issued && !string.IsNullOrEmpty(body.Token) && !string.IsNullOrEmpty(body.Email) && !string.IsNullOrEmpty(body.Name))
            {
                return ForgotPasswordApiResult.IssuedResult(body.Token, body.Email, body.Name);
            }

            return ForgotPasswordApiResult.NotIssuedResult();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Doğrulama bağlantısı yeniden gönderme API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return ForgotPasswordApiResult.ServiceUnavailableResult();
        }
    }

    public async Task LogoutAsync(string token, string clientIp, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout");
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
                _logger.LogError("Çıkış denetim kaydı API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Çıkış denetim kaydı API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
        }
    }
}

// API'nin ham JSON gövdelerini okumak için; controller'lar yalnızca *ApiResult tiplerini görür.
internal class RegisterResponseApiModel
{
    public bool Created { get; set; }
    public string? Token { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }
}

internal class ConfirmEmailResponseApiModel
{
    public bool Success { get; set; }
}

internal class ForgotPasswordResponseApiModel
{
    public bool Issued { get; set; }
    public string? Token { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }

    // "PasswordReset" ya da "EmailConfirmation"; resend-confirmation yanıtında yok.
    public string? Purpose { get; set; }
}

internal class ValidateResetTokenResponseApiModel
{
    public bool Valid { get; set; }
    public string? DisplayName { get; set; }
}

internal class SetPasswordResponseApiModel
{
    public bool Success { get; set; }
    public bool Invalid { get; set; }
    public string? DisplayName { get; set; }
    public string? ErrorMessage { get; set; }
}
