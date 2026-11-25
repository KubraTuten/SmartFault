using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Services;

// Hesap oluşturma, tekillik/durum kontrolü ve token üretimi API'de (IUserApi).
// E-postanın kendisi Web'de kalır ki SMTP sırları tek yerde dursun.
public class AccountInvitationService : IAccountInvitationService
{
    private readonly IUserApi _userApi;
    private readonly IEmailSender _email;
    private readonly EmailOptions _emailOptions;
    private readonly LinkGenerator _links;
    private readonly IHttpContextAccessor _http;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<AccountInvitationService> _logger;

    public AccountInvitationService(
        IUserApi userApi,
        IEmailSender email,
        IOptions<EmailOptions> emailOptions,
        LinkGenerator links,
        IHttpContextAccessor http,
        IWebHostEnvironment env,
        ILogger<AccountInvitationService> logger)
    {
        _userApi = userApi;
        _email = email;
        _emailOptions = emailOptions.Value;
        _links = links;
        _http = http;
        _env = env;
        _logger = logger;
    }

    public async Task<InviteResult> InviteAsync(
        string name, string email, string phone, Role role, int? employeeId,
        int? invitedByUserId, string clientIp, CancellationToken ct = default)
    {
        var token = await GetAccessTokenAsync();
        if (token is null)
        {
            return InviteResult.Fail("Oturum bilgisi eksik; lütfen yeniden giriş yapın.");
        }

        var request = new InviteUserRequest { Name = name, Email = email, Phone = phone, Role = role, EmployeeId = employeeId };
        var result = await _userApi.InviteAsync(token, request, clientIp, ct);

        return await ToInviteResultAsync(result, ct);
    }

    public async Task<InviteResult> ResendActivationAsync(
        int userId, int? byUserId, string clientIp, CancellationToken ct = default)
    {
        var token = await GetAccessTokenAsync();
        if (token is null)
        {
            return InviteResult.Fail("Oturum bilgisi eksik; lütfen yeniden giriş yapın.");
        }

        var result = await _userApi.ResendInvitationAsync(token, userId, clientIp, ct);
        return await ToInviteResultAsync(result, ct);
    }

    public async Task<InviteResult> SendPasswordResetAsync(
        int userId, int? byUserId, string clientIp, CancellationToken ct = default)
    {
        var token = await GetAccessTokenAsync();
        if (token is null)
        {
            return InviteResult.Fail("Oturum bilgisi eksik; lütfen yeniden giriş yapın.");
        }

        // EmailConfigured API'ye gönderilir: etkin hesapta SMTP yoksa istek reddedilir,
        // hiç etkinleşmemiş hesapta aktivasyon her zaman devam eder.
        var result = await _userApi.SendPasswordResetAsync(token, userId, _emailOptions.IsConfigured, clientIp, ct);
        return await ToInviteResultAsync(result, ct);
    }

    // Üç ucun ortak adımı: Issued ise linki kurup e-postayı gönderir, olmazsa bağlantıyı gösterir.
    private async Task<InviteResult> ToInviteResultAsync(AdminIssueResult result, CancellationToken ct)
    {
        switch (result.Outcome)
        {
            case AdminIssueOutcome.NotFound:
                return InviteResult.Fail("Kullanıcı bulunamadı.");

            case AdminIssueOutcome.Fail:
                return InviteResult.Fail(result.ErrorMessage ?? "İşlem gerçekleştirilemedi.");

            case AdminIssueOutcome.ServiceUnavailable:
                _logger.LogError("Davet/sıfırlama sirasinda SmartFault.Api'ye ulasilamadi veya beklenmeyen bir yanit alindi.");
                return InviteResult.Fail("İşlem şu anda gerçekleştirilemiyor. Lütfen daha sonra tekrar deneyin.");

            case AdminIssueOutcome.Issued:
                return result.Purpose == nameof(AccountTokenPurpose.PasswordReset)
                    ? await SendPasswordResetEmailAsync(result, ct)
                    : await SendActivationEmailAsync(result, ct);

            default:
                return InviteResult.Fail("İşlem gerçekleştirilemedi.");
        }
    }

    private async Task<InviteResult> SendActivationEmailAsync(AdminIssueResult result, CancellationToken ct)
    {
        var link = BuildLink(result.Token!, AccountTokenPurpose.Activation);

        // Bağlantıyı yöneticiye göstermek yalnızca Development kolaylığıdır.
        if (!_emailOptions.IsConfigured && !_env.IsDevelopment())
        {
            _logger.LogError("SMTP not configured outside Development; activation link for {Email} was not shown.", result.Email);
            return InviteResult.Fail("Giden e-posta yapılandırılmadığı için aktivasyon bağlantısı gönderilemedi. Sistem yöneticisine başvurun.");
        }

        if (!_emailOptions.IsConfigured)
        {
            _logger.LogWarning(
                "SMTP not configured; activation link for {Email} is shown to the admin instead of emailed.",
                result.Email);
            return InviteResult.WithLink(
                $"Giden e-posta yapılandırılmadığı için hiçbir şey gönderilmedi. Bu tek kullanımlık aktivasyon bağlantısını doğrudan {result.Email} adresine iletin (bu bir bağlantıdır, parola değil):",
                link);
        }

        try
        {
            await _email.SendAsync(
                result.Email!, result.Name!,
                "SmartFault — hesabınızı etkinleştirin",
                EmailTemplates.Activation(result.Name!, link, hoursValid: 72), ct);

            return InviteResult.Success($"{result.Email} adresine bir aktivasyon bağlantısı gönderildi.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send activation email to {Email}.", result.Email);

            // Hesap + token duruyor; yönetici "Daveti yeniden gönder" ile tekrar deneyebilir.
            // Bağlantıyı yöneticiye göstermek yalnızca Development kolaylığıdır.
            if (!_env.IsDevelopment())
            {
                return InviteResult.SendFailed(
                    $"Aktivasyon e-postası {result.Email} adresine gönderilemedi; hesap etkinleştirilmeyi bekliyor. " +
                    "Kullanıcılar ekranındaki \"Aktivasyon davetini yeniden gönder\" düğmesiyle tekrar göndermeyi deneyin.");
            }

            return InviteResult.WithLink(
                $"Hesap oluşturuldu ancak aktivasyon e-postası gönderilemedi. \"Daveti yeniden gönder\"i kullanın veya bu tek kullanımlık bağlantıyı doğrudan {result.Email} adresine iletin:",
                link);
        }
    }

    private async Task<InviteResult> SendPasswordResetEmailAsync(AdminIssueResult result, CancellationToken ct)
    {
        var link = BuildLink(result.Token!, AccountTokenPurpose.PasswordReset);

        try
        {
            await _email.SendAsync(
                result.Email!, result.Name!,
                "SmartFault — parola sıfırlama",
                EmailTemplates.PasswordReset(result.Name!, link, minutesValid: 60), ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send admin-initiated reset email to {Email}.", result.Email);
            // Sıfırlama bağlantısı hiçbir ortamda yöneticiye gösterilmez.
            return InviteResult.Fail(
                $"Şifre sıfırlama e-postası {result.Email} adresine gönderilemedi. \"Şifre sıfırlama bağlantısı gönder\" düğmesiyle tekrar göndermeyi deneyin.");
        }

        return InviteResult.Success($"{result.Email} adresine bir şifre sıfırlama bağlantısı gönderildi.");
    }

    private async Task<string?> GetAccessTokenAsync()
    {
        var httpContext = _http.HttpContext;
        return httpContext is null ? null : await httpContext.GetTokenAsync("access_token");
    }

    private string BuildLink(string rawToken, AccountTokenPurpose purpose)
    {
        var httpContext = _http.HttpContext
            ?? throw new InvalidOperationException("Activation link requires an active HTTP request.");

        // area = "" → Operations alanından çağrılsa bile kök AccountController'a çözülür.
        return _links.GetUriByAction(
            httpContext,
            action: "SetPassword",
            controller: "Account",
            values: new { area = "", token = rawToken, purpose })!;
    }
}
