using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SmartFault.Web.Extensions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Controllers;

// Tüm hesap işlemleri SmartFault.Api üzerinden; bu controller _context kullanmaz.
// Web'deki AccountToken entity kopyası yalnızca migration'lar için duruyor.
public class AccountController : Controller
{
    private readonly ILogger<AccountController> _logger;
    private readonly IEmailSender _email;
    private readonly EmailOptions _emailOptions;
    private readonly IAuthApi _authApi;
    private readonly INotificationApi _notificationApi;

    public AccountController(
        ILogger<AccountController> logger,
        IEmailSender email,
        IOptions<EmailOptions> emailOptions,
        IAuthApi authApi,
        INotificationApi notificationApi)
    {
        _logger = logger;
        _email = email;
        _emailOptions = emailOptions.Value;
        _authApi = authApi;
        _notificationApi = notificationApi;
    }

    // Kimlik, API'nin ürettiği JWT'nin claim'lerinden kurulur; yalnızca ihtiyaç duyulanlar seçilir.
    private static readonly HashSet<string> IdentityClaimTypes = new()
    {
        ClaimTypes.NameIdentifier, ClaimTypes.Name, ClaimTypes.Email, ClaimTypes.Role,
        "SecurityStamp", "EmployeeId"
    };

    private static ClaimsIdentity BuildIdentityFromClaims(IEnumerable<Claim> jwtClaims)
    {
        var claims = jwtClaims
            .Where(c => IdentityClaimTypes.Contains(c.Type))
            .ToList();

        return new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme,
            ClaimTypes.Name,
            ClaimTypes.Role);
    }

    // Uygulama loglarında kişisel veri tutulmaz; yalnızca kullanıcı Id'si kaydedilir.

    private string ClientIp => HttpContext.GetClientIp();

    [HttpGet]
    public IActionResult Login() => View();

    // Rate limiting kaynak bazlı, hesap kilitleme ise hesap bazlı koruma sağlar.
    [EnableRateLimiting("login")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string portal, string email, string password, bool remember = false)
    {
        // Kilitleme, sayaç, SecurityStamp ve denetim kaydı API'de — Web aynı işi tekrarlamaz.
        var result = await _authApi.LoginAsync(portal, email, password, ClientIp, HttpContext.RequestAborted);

        if (result.Outcome == LoginOutcome.ServiceUnavailable)
        {
            _logger.LogError("Login sirasinda SmartFault.Api'ye ulasilamadi veya beklenmeyen bir yanit alindi.");
            ModelState.AddModelError(string.Empty,
                "Giriş şu anda gerçekleştirilemiyor. Lütfen birkaç dakika sonra tekrar deneyin.");
            return View();
        }

        if (result.Outcome == LoginOutcome.InvalidCredentials)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View();
        }

        // Parola doğru ama e-posta doğrulanmamış: görünüm "Bağlantıyı yeniden gönder" düğmesini gösterir.
        if (result.Outcome == LoginOutcome.EmailNotConfirmed)
        {
            ViewBag.UnconfirmedEmail = email;
            return View();
        }
        // API başarılı girişte JWT döndürmüş olmalı.
     
        if (string.IsNullOrWhiteSpace(result.Token))
        {
            _logger.LogError("Login başarılı görünüyor ancak API JWT token döndürmedi.");

            ModelState.AddModelError(
                string.Empty,
                "Giriş şu anda gerçekleştirilemiyor. Lütfen daha sonra tekrar deneyin.");

            return View();
        }

        // Kimlik JWT'nin claim'lerinden kurulur.
        var jwtClaims = new JwtSecurityTokenHandler()
            .ReadJwtToken(result.Token)
            .Claims;

        var identity = BuildIdentityFromClaims(jwtClaims);

        // Remember me seçimine göre oturum kalıcı hale getirilir.
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = remember,
            ExpiresUtc = remember ? DateTimeOffset.UtcNow.AddDays(30) : null
        };

        // JWT çerezin yanında şifreli saklanır; Web bunu Authorization: Bearer başlığına ekler.
        authProperties.StoreTokens(new[]
        {
            new AuthenticationToken { Name = "access_token", Value = result.Token! }
        });

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            authProperties);

        return portal switch
        {
            "Customer" => RedirectToAction("Index", "Home", new { area = "Customer" }),
            "Field" => RedirectToAction("Index", "Home", new { area = "Field" }),
            "Operations" => RedirectToAction("Index", "Home", new { area = "Operations" }),
            _ => RedirectToAction("Login")
        };
    }

    // Denetim kaydı API'de. Token çerez kapatılmadan önce alınır, sonrasında okunamaz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var token = await HttpContext.GetTokenAsync("access_token");

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        if (!string.IsNullOrEmpty(token))
        {
            await _authApi.LogoutAsync(token, ClientIp, HttpContext.RequestAborted);
        }

        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        string firstName,
        string lastName,
        string email,
        string phone,
        string password,
        string confirmPassword,
        string countryCode = "")
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            ModelState.AddModelError(string.Empty, "Ad ve soyad zorunludur.");
            return View();
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ModelState.AddModelError(string.Empty, "E-posta ve şifre zorunludur.");
            return View();
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            ModelState.AddModelError(string.Empty, "Telefon numarası zorunludur.");
            return View();
        }

        if (firstName.Length > InputLimits.Name || lastName.Length > InputLimits.Name)
        {
            ModelState.AddModelError(string.Empty, $"Ad ve soyad en fazla {InputLimits.Name} karakter olabilir.");
            return View();
        }

        if (!new EmailAddressAttribute().IsValid(email) || email.Length > InputLimits.Email)
        {
            ModelState.AddModelError(string.Empty, "Lütfen geçerli bir e-posta adresi girin.");
            return View();
        }

        // Telefon E.164'e normalize edilir; geçersiz veya aşırı uzun değer reddedilir.
        if (!PhoneNumber.TryNormalize(countryCode, phone, out var normalizedPhone, out var phoneError))
        {
            ModelState.AddModelError(string.Empty, phoneError);
            return View();
        }

        // Şifre kuralları PasswordPolicy üzerinden doğrulanır.
        if (!PasswordPolicy.Validate(password, email, $"{firstName} {lastName}", out var policyError))
        {
            ModelState.AddModelError(string.Empty, policyError);
            return View();
        }

        if (password != confirmPassword)
        {
            ModelState.AddModelError(string.Empty, "Şifre ve şifre tekrarı eşleşmiyor.");
            return View();
        }

        // Kayıt API üzerinden: tekillik, şifre politikası ve hesap oluşturma orada.
        // Kullanıcıya gösterilen hata mesajı API'den aynen gelir.
        var name = $"{firstName} {lastName}".Trim();

        var result = await _authApi.RegisterAsync(name, email, normalizedPhone, password, ClientIp, HttpContext.RequestAborted);

        if (result.Outcome == RegisterOutcome.ServiceUnavailable)
        {
            _logger.LogError("Register sirasinda SmartFault.Api'ye ulasilamadi veya beklenmeyen bir yanit alindi.");
            ModelState.AddModelError(string.Empty,
                "Hesap şu anda oluşturulamıyor. Lütfen birkaç dakika sonra tekrar deneyin.");
            return View();
        }

        if (result.Outcome == RegisterOutcome.Fail)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hesap oluşturulamadı.");
            return View();
        }

        // Oturum açılmaz. Yeni hesaba doğrulama bağlantısı, kayıtlı adrese "kayıt denendi"
        // e-postası gider; ekranda iki durum ayırt edilmez.
        if (result.Outcome == RegisterOutcome.Created)
        {
            await SendConfirmationEmailAsync(result.Email!, result.Name!, result.Token!);
        }
        else
        {
            await TrySendAsync(result.Email!, result.Name!,
                "SmartFault — bu adresle kayıt olunmaya çalışıldı",
                EmailTemplates.RegistrationAttempt(result.Name!,
                    Url.Action("Login", "Account", null, Request.Scheme)!,
                    Url.Action("ForgotPassword", "Account", null, Request.Scheme)!));
        }

        return RedirectToAction(nameof(RegisterConfirmation));
    }

    // Kayıttan sonra her durumda gösterilen sayfa.
    [HttpGet]
    public IActionResult RegisterConfirmation() => View();

    // E-postadaki doğrulama bağlantısı. GET token'ı tüketmez; e-posta istemcilerinin bağlantıyı
    // önceden açması hesabı etkinleştirip bağlantıyı harcamasın diye etkinleştirme POST ile yapılır.
    [EnableRateLimiting("password-reset")]
    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string token)
    {
        // Token'sız istek API'ye gitmez; hizmet hatası değil, geçersiz bağlantıdır.
        if (string.IsNullOrWhiteSpace(token))
        {
            ViewBag.Invalid = true;
            return View();
        }

        var result = await _authApi.ValidateResetTokenAsync(token, AccountTokenPurpose.EmailConfirmation, HttpContext.RequestAborted);

        ViewBag.ServiceError = result.Outcome == ValidateResetTokenOutcome.ServiceUnavailable;
        ViewBag.Invalid = result.Outcome == ValidateResetTokenOutcome.Invalid;
        ViewBag.Token = token;
        ViewBag.DisplayName = result.DisplayName ?? "";
        return View();
    }

    [EnableRateLimiting("password-reset")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("ConfirmEmail")]
    public async Task<IActionResult> ConfirmEmailPost(string token)
    {
        var outcome = string.IsNullOrWhiteSpace(token)
            ? ConfirmEmailOutcome.Invalid
            : await _authApi.ConfirmEmailAsync(token, ClientIp, HttpContext.RequestAborted);

        if (outcome == ConfirmEmailOutcome.Confirmed)
        {
            TempData["LoginMessage"] = "E-posta adresiniz doğrulandı ve hesabınız etkinleştirildi. Şimdi giriş yapabilirsiniz.";
            return RedirectToAction(nameof(Login));
        }

        ViewBag.ServiceError = outcome == ConfirmEmailOutcome.ServiceUnavailable;
        ViewBag.Invalid = outcome == ConfirmEmailOutcome.Invalid;
        return View("ConfirmEmail");
    }

    // Girişte "E-postanızı doğrulayın" uyarısındaki düğme. Yanıt her durumda aynıdır.
    [EnableRateLimiting("email-confirmation")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendConfirmation(string email)
    {
        var result = await _authApi.ResendConfirmationAsync(email ?? "", ClientIp, HttpContext.RequestAborted);

        if (result.Outcome == ForgotPasswordOutcome.ServiceUnavailable)
        {
            ModelState.AddModelError(string.Empty,
                "Bağlantı şu anda gönderilemiyor. Lütfen birkaç dakika sonra tekrar deneyin.");
            return View(nameof(Login));
        }

        if (result.Outcome == ForgotPasswordOutcome.Issued)
        {
            await SendConfirmationEmailAsync(result.Email!, result.Name!, result.Token!);
        }

        TempData["LoginMessage"] = "Bu adres doğrulama bekliyorsa yeni bir etkinleştirme bağlantısı gönderildi. E-postanızı kontrol edin.";
        return RedirectToAction(nameof(Login));
    }

    private Task SendConfirmationEmailAsync(string email, string name, string token)
    {
        var link = Url.Action(nameof(ConfirmEmail), "Account", new { token }, Request.Scheme)!;
        return TrySendAsync(email, name, "SmartFault — e-posta adresinizi doğrulayın",
            EmailTemplates.EmailConfirmation(name, link, hoursValid: 24));
    }

    // Gönderim hatası kullanıcıya yansıtılmaz (adresin kayıtlı olduğu anlaşılırdı), log'a yazılır.
    private async Task TrySendAsync(string email, string name, string subject, string html)
    {
        try
        {
            await _email.SendAsync(email, name, subject, html);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send account email with subject {Subject}.", subject);
        }
    }

    // Sahiplik kontrolü ve okundu işaretleme API'de; yönlendirme Web'in işi.
    [Authorize]
    public async Task<IActionResult> OpenNotification(int id)
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["NotificationError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction("Notifications", "Home", new { area = roleClaim });
        }

        var result = await _notificationApi.OpenAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["NotificationError"] = result.ErrorMessage;
            return RedirectToAction("Notifications", "Home", new { area = roleClaim });
        }

        if (!string.IsNullOrEmpty(result.TargetUrl))
        {
            return LocalRedirect(result.TargetUrl);
        }

        return RedirectToAction("Notifications", "Home", new { area = roleClaim });
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View();

    // Kaynak bazlı sınırlama: aynı IP/kullanıcı parola sıfırlama uç noktalarını
    // yoğun deneyemez. Hesap kilitlenmez (kilitlemeyle DoS önlenir).
    [EnableRateLimiting("password-reset")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(string email)
    {
        // Yanıt her durumda aynıdır — girilen e-postanın bir hesaba ait olup
        // olmadığı sızdırılmaz (account enumeration'a karşı).
        ViewBag.Submitted = true;

        // SMTP yapılandırılmamışsa bağlantı kullanıcıya ulaştırılamaz; boş yere
        // API'ye gitmeyiz. View, e-postanın yapılandırılmadığını dürüstçe söyler.
        ViewBag.EmailConfigured = _emailOptions.IsConfigured;
        if (!_emailOptions.IsConfigured)
        {
            _logger.LogWarning(
                "ForgotPassword requested but SMTP is not configured; no reset link issued.");
            return View();
        }

        // Token üretimi ve denetim kaydı API'de. E-posta gönderimi Web'de kalıyor:
        // SMTP sırları tek yerde dursun, API Web'in URL yapısını bilmek zorunda kalmasın diye.
        var result = await _authApi.ForgotPasswordAsync(email, ClientIp, HttpContext.RequestAborted);

        if (result.Outcome == ForgotPasswordOutcome.ServiceUnavailable)
        {
            _logger.LogError("ForgotPassword sirasinda SmartFault.Api'ye ulasilamadi veya beklenmeyen bir yanit alindi.");
            // "Hesap yok" ile "API'ye ulaşılamadı" aynı ekranda karıştırılmaz; ikincisi gerçek bir arızadır.
            ViewBag.ServiceError = true;
            return View();
        }

        // Doğrulama bekleyen müşteriye sıfırlama yerine doğrulama bağlantısı gider; ekran aynı kalır.
        if (result.Outcome == ForgotPasswordOutcome.Issued && result.Purpose == AccountTokenPurpose.EmailConfirmation)
        {
            await SendConfirmationEmailAsync(result.Email!, result.Name!, result.Token!);
        }
        else if (result.Outcome == ForgotPasswordOutcome.Issued)
        {
            var link = Url.Action(
                "SetPassword", "Account",
                new { token = result.Token, purpose = AccountTokenPurpose.PasswordReset },
                Request.Scheme)!;

            try
            {
                await _email.SendAsync(
                    result.Email!, result.Name!,
                    "SmartFault — parola sıfırlama",
                    EmailTemplates.PasswordReset(result.Name!, link, minutesValid: 60));
            }
            catch (Exception ex)
            {
                // Gönderim hatası kullanıcıya yansıtılmaz (aksi halde hesabın var
                // olduğu anlaşılırdı). Teknik log'a yazılır.
                _logger.LogError(ex, "Failed to send password-reset email. Email={Email}", result.Email);
            }
        }

        // NotIssued: hesap yok/pasif — ekranda hiçbir fark gösterilmez.
        return View();
    }

    // E-postadaki bağlantıdan gelinen sayfa. Hem yeni hesap aktivasyonu
    // (ilk parola) hem de parola sıfırlama için ortak.
    [EnableRateLimiting("password-reset")]
    [HttpGet]
    public async Task<IActionResult> SetPassword(string token, AccountTokenPurpose purpose)
    {
        // E-posta doğrulama token'ı bu sayfada kullanılamaz.
        if (!IsPasswordPurpose(purpose))
        {
            ViewBag.Invalid = true;
            return View();
        }

        // Token tüketilmeden, yalnızca görüntüleme için doğrulanır.
        var result = await _authApi.ValidateResetTokenAsync(token, purpose, HttpContext.RequestAborted);

        if (result.Outcome == ValidateResetTokenOutcome.ServiceUnavailable)
        {
            ViewBag.ServiceError = true;
            return View();
        }

        if (result.Outcome == ValidateResetTokenOutcome.Invalid)
        {
            ViewBag.Invalid = true;
            return View();
        }

        ViewBag.Token = token;
        ViewBag.Purpose = purpose;
        ViewBag.DisplayName = result.DisplayName ?? "";
        return View();
    }

    [EnableRateLimiting("password-reset")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPassword(
        string token,
        AccountTokenPurpose purpose,
        string newPassword,
        string confirmPassword)
    {
        if (!IsPasswordPurpose(purpose))
        {
            ViewBag.Invalid = true;
            return View();
        }

        // Token GET ile POST arasında tüketilmiş olabilir; burada tüketmeden yeniden doğrulanır.
        // Asıl tüketen doğrulama SetPasswordAsync'te.
        var validation = await _authApi.ValidateResetTokenAsync(token, purpose, HttpContext.RequestAborted);

        if (validation.Outcome == ValidateResetTokenOutcome.ServiceUnavailable)
        {
            ViewBag.ServiceError = true;
            return View();
        }

        if (validation.Outcome == ValidateResetTokenOutcome.Invalid)
        {
            ViewBag.Invalid = true;
            return View();
        }

        ViewBag.Token = token;
        ViewBag.Purpose = purpose;
        ViewBag.DisplayName = validation.DisplayName ?? "";

        if (newPassword != confirmPassword)
        {
            ModelState.AddModelError(string.Empty, "Şifre ve şifre tekrarı eşleşmiyor.");
            return View();
        }

        // Şifre politikası, uygulama ve token tüketimi API'de.
        var result = await _authApi.SetPasswordAsync(token, purpose, newPassword, ClientIp, HttpContext.RequestAborted);

        if (result.Outcome == SetPasswordOutcome.ServiceUnavailable)
        {
            ViewBag.ServiceError = true;
            return View();
        }

        if (result.Outcome == SetPasswordOutcome.Invalid)
        {
            // Nadir yarış durumu: yukarıdaki doğrulamadan sonra, biz şifre
            // politikasını uygulamaya çalışırken token tüketildi/süresi doldu.
            ViewBag.Invalid = true;
            return View();
        }

        if (result.Outcome == SetPasswordOutcome.PolicyViolation)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Şifre belirlenemedi.");
            return View();
        }

        // Oturum açılmaz; kullanıcı yeni parolasıyla normal giriş yapar.
        TempData["LoginMessage"] = purpose == AccountTokenPurpose.Activation
            ? "Hesabınız hazır. Yeni şifrenizle giriş yapın."
            : "Şifreniz değiştirildi. Yeni şifrenizle giriş yapın.";

        return RedirectToAction("Login");
    }

    private static bool IsPasswordPurpose(AccountTokenPurpose purpose) =>
        purpose is AccountTokenPurpose.Activation or AccountTokenPurpose.PasswordReset;

    // Giriş yapan kullanıcı kendi şifresini değiştirebilir.
    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View();

    // Mevcut şifre doğrulaması ve politika API'de. Başarıda yeni bir JWT döner;
    // Web çerezi tazelemezse eski token periyodik oturum kontrolünde geçersiz sayılırdı.
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        string currentPassword,
        string newPassword,
        string confirmPassword)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account");
        }

        if (newPassword != confirmPassword)
        {
            ModelState.AddModelError(string.Empty, "Yeni şifre ve şifre tekrarı eşleşmiyor.");
            return View();
        }

        var result = await _authApi.ChangePasswordAsync(token, currentPassword ?? "", newPassword, ClientIp, HttpContext.RequestAborted);

        if (result.Outcome == ChangePasswordOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == ChangePasswordOutcome.ServiceUnavailable)
        {
            _logger.LogError("ChangePassword sirasinda SmartFault.Api'ye ulasilamadi veya beklenmeyen bir yanit alindi.");
            ModelState.AddModelError(string.Empty,
                "Şifre şu anda değiştirilemiyor. Lütfen birkaç dakika sonra tekrar deneyin.");
            return View();
        }

        if (result.Outcome == ChangePasswordOutcome.Fail)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Şifre değiştirilemedi.");
            return View();
        }

        var jwtClaims = new JwtSecurityTokenHandler().ReadJwtToken(result.Token).Claims;
        var identity = BuildIdentityFromClaims(jwtClaims);

        var currentAuth = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties { IsPersistent = currentAuth.Properties?.IsPersistent ?? true };
        authProperties.StoreTokens(new[]
        {
            new AuthenticationToken { Name = "access_token", Value = result.Token! }
        });

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            authProperties);

        // Şifre değişikliğinden sonra kullanıcı kendi Profile sayfasına yönlendirilir.
        var roleClaim = identity.FindFirst(ClaimTypes.Role)?.Value ?? "";
        return RedirectToAction("Profile", "Home", new { area = roleClaim });
    }
}