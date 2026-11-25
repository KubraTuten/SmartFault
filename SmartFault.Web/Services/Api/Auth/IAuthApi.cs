using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki giriş (kimlik doğrulama) uç noktasına erişim.
public interface IAuthApi
{
    // Sonuç üç halden biri: Success, InvalidCredentials (401, hepsi aynı genel mesaj),
    // ServiceUnavailable (API'ye ulaşılamadı) — karışırsa API kapalıyken yanlış mesaj gösterirdik.
    Task<LoginApiResult> LoginAsync(
        string portal, string email, string password, string clientIp, CancellationToken ct = default);

    // Çerez oturumunun geçerliliğini periyodik kontrol eder (Bearer olarak GET /api/auth/me).
    // Valid/Invalid (401, oturum kapatılır)/Unavailable (API kesintisi, oturuma dokunulmaz).
    Task<SessionCheckOutcome> CheckSessionAsync(string token, CancellationToken ct = default);

    // Kayıt API'de: Created (yeni pending hesap + doğrulama token'ı)/AlreadyRegistered (hesap
    // açılmadı)/Fail (400, mesaj aynen gösterilir)/ServiceUnavailable. Oturum açılmaz.
    Task<RegisterApiResult> RegisterAsync(
        string name, string email, string phone, string password, string clientIp, CancellationToken ct = default);

    // ChangePassword artık DB'ye değil API'ye erişir; başarıda yeni JWT ile çerez tazelenir.
    // Success/NotFound(404)/Fail(400, mesaj aynen gösterilir)/ServiceUnavailable.
    Task<ChangePasswordApiResult> ChangePasswordAsync(
        string token, string currentPassword, string newPassword, string clientIp, CancellationToken ct = default);

    // SMTP kontrolü ve e-posta Web'de kalır; bu çağrı yalnızca token üretir.
    // Issued/NotIssued (hesap yok/pasif, ekranda fark gösterilmez)/ServiceUnavailable.
    Task<ForgotPasswordApiResult> ForgotPasswordAsync(string email, string clientIp, CancellationToken ct = default);

    // SetPassword'un GET adımı: token'ı tüketmeden doğrular, yalnızca görüntüleme için.
    Task<ValidateResetTokenApiResult> ValidateResetTokenAsync(
        string token, AccountTokenPurpose purpose, CancellationToken ct = default);

    // SetPassword'un POST adımı: token'ı yeniden doğrular, yeni şifreyi uygular ve tüketir.
    Task<SetPasswordApiResult> SetPasswordAsync(
        string token, AccountTokenPurpose purpose, string newPassword, string clientIp, CancellationToken ct = default);

    // E-posta doğrulama bağlantısının POST adımı: token'ı tüketir, hesabı etkinleştirir.
    Task<ConfirmEmailOutcome> ConfirmEmailAsync(string token, string clientIp, CancellationToken ct = default);

    // Doğrulama bağlantısını yeniden üretir. Issued/NotIssued (ekranda fark gösterilmez)/ServiceUnavailable.
    Task<ForgotPasswordApiResult> ResendConfirmationAsync(string email, string clientIp, CancellationToken ct = default);

    // Logout'un kendi denetim kaydı; başarısız olsa da çıkış işlemi engellenmez.
    Task LogoutAsync(string token, string clientIp, CancellationToken ct = default);
}

public enum LoginOutcome
{
    Success,
    InvalidCredentials,

    // Parola doğru ama self-servis müşteri e-postasını henüz doğrulamadı (API 403).
    EmailNotConfirmed,
    ServiceUnavailable
}

public enum RegisterOutcome
{
    Created,
    AlreadyRegistered,
    Fail,
    ServiceUnavailable
}

// RegisterAsync sonucu. Token yalnızca Created, Email/Name Created ve AlreadyRegistered durumunda doludur.
public class RegisterApiResult
{
    public RegisterOutcome Outcome { get; private init; }
    public string? Token { get; private init; }
    public string? Email { get; private init; }
    public string? Name { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static RegisterApiResult Created(string token, string email, string name) =>
        new() { Outcome = RegisterOutcome.Created, Token = token, Email = email, Name = name };
    public static RegisterApiResult AlreadyRegistered(string email, string name) =>
        new() { Outcome = RegisterOutcome.AlreadyRegistered, Email = email, Name = name };
    public static RegisterApiResult Fail(string message) => new() { Outcome = RegisterOutcome.Fail, ErrorMessage = message };
    public static RegisterApiResult ServiceUnavailable() => new() { Outcome = RegisterOutcome.ServiceUnavailable };
}

public enum ChangePasswordOutcome
{
    Success,
    Fail,
    NotFound,
    ServiceUnavailable
}

// ChangePasswordAsync sonucu. Token yalnızca Success durumunda doludur.
public class ChangePasswordApiResult
{
    public ChangePasswordOutcome Outcome { get; private init; }
    public string? Token { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static ChangePasswordApiResult Success(string token) => new() { Outcome = ChangePasswordOutcome.Success, Token = token };
    public static ChangePasswordApiResult Fail(string message) => new() { Outcome = ChangePasswordOutcome.Fail, ErrorMessage = message };
    public static ChangePasswordApiResult NotFoundResult() => new() { Outcome = ChangePasswordOutcome.NotFound };
    public static ChangePasswordApiResult ServiceUnavailable() => new() { Outcome = ChangePasswordOutcome.ServiceUnavailable };
}

public enum ForgotPasswordOutcome
{
    Issued,
    NotIssued,
    ServiceUnavailable
}

// ForgotPasswordAsync sonucu. Token/Email/Name yalnızca Issued durumunda doludur.
public class ForgotPasswordApiResult
{
    public ForgotPasswordOutcome Outcome { get; private init; }
    public string? Token { get; private init; }
    public string? Email { get; private init; }
    public string? Name { get; private init; }

    // Issued iken token'ın amacı; şifremi unuttumda doğrulama bekleyen hesapta EmailConfirmation olur.
    public AccountTokenPurpose Purpose { get; private init; } = AccountTokenPurpose.PasswordReset;

    public static ForgotPasswordApiResult IssuedResult(string token, string email, string name,
        AccountTokenPurpose purpose = AccountTokenPurpose.PasswordReset) =>
        new() { Outcome = ForgotPasswordOutcome.Issued, Token = token, Email = email, Name = name, Purpose = purpose };
    public static ForgotPasswordApiResult NotIssuedResult() => new() { Outcome = ForgotPasswordOutcome.NotIssued };
    public static ForgotPasswordApiResult ServiceUnavailableResult() => new() { Outcome = ForgotPasswordOutcome.ServiceUnavailable };
}

public enum ValidateResetTokenOutcome
{
    Valid,
    Invalid,
    ServiceUnavailable
}

// ValidateResetTokenAsync sonucu. DisplayName yalnızca Valid durumunda dolu olabilir.
public class ValidateResetTokenApiResult
{
    public ValidateResetTokenOutcome Outcome { get; private init; }
    public string? DisplayName { get; private init; }

    public static ValidateResetTokenApiResult ValidResult(string? displayName) =>
        new() { Outcome = ValidateResetTokenOutcome.Valid, DisplayName = displayName };
    public static ValidateResetTokenApiResult InvalidResult() => new() { Outcome = ValidateResetTokenOutcome.Invalid };
    public static ValidateResetTokenApiResult ServiceUnavailableResult() => new() { Outcome = ValidateResetTokenOutcome.ServiceUnavailable };
}

public enum SetPasswordOutcome
{
    Success,
    Invalid,
    PolicyViolation,
    ServiceUnavailable
}

// SetPasswordAsync sonucu. DisplayName/ErrorMessage yalnızca PolicyViolation
// durumunda doludur (token geçerliydi ama yeni şifre kurallara uymadı).
public class SetPasswordApiResult
{
    public SetPasswordOutcome Outcome { get; private init; }
    public string? DisplayName { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static SetPasswordApiResult SuccessResult() => new() { Outcome = SetPasswordOutcome.Success };
    public static SetPasswordApiResult InvalidResult() => new() { Outcome = SetPasswordOutcome.Invalid };
    public static SetPasswordApiResult PolicyViolationResult(string displayName, string error) =>
        new() { Outcome = SetPasswordOutcome.PolicyViolation, DisplayName = displayName, ErrorMessage = error };
    public static SetPasswordApiResult ServiceUnavailableResult() => new() { Outcome = SetPasswordOutcome.ServiceUnavailable };
}

public enum ConfirmEmailOutcome
{
    Confirmed,
    Invalid,
    ServiceUnavailable
}

public enum SessionCheckOutcome
{
    Valid,
    Invalid,
    Unavailable
}

// LoginAsync sonucu. Token yalnızca Success durumunda doludur.
public class LoginApiResult
{
    public LoginOutcome Outcome { get; private init; }
    public string? Token { get; private init; }

    public static LoginApiResult Success(string token) => new() { Outcome = LoginOutcome.Success, Token = token };
    public static LoginApiResult InvalidCredentials() => new() { Outcome = LoginOutcome.InvalidCredentials };
    public static LoginApiResult EmailNotConfirmed() => new() { Outcome = LoginOutcome.EmailNotConfirmed };
    public static LoginApiResult ServiceUnavailable() => new() { Outcome = LoginOutcome.ServiceUnavailable };
}
