using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;
using SmartFault.Api.Helpers;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Kimlik doğrulama uçları. Kilitleme eşiği/süresi ve hata mesajı Web ile aynı.
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    // 5 başarısız girişte hesap 15 dakika kilitlenir.
    private const int MaxFailedLogins = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    // Hesabın var olup olmadığını sızdırmamak için tüm başarısızlıklarda aynı mesaj.
    private const string GenericFailure = "E-posta veya şifre hatalı.";

    private readonly SmartFaultDbContext _context;
    private readonly ITokenService _tokens;
    private readonly IAuditService _audit;
    private readonly IAccountTokenService _accountTokens;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        SmartFaultDbContext context,
        ITokenService tokens,
        IAuditService audit,
        IAccountTokenService accountTokens,
        ILogger<AuthController> logger)
    {
        _context = context;
        _tokens = tokens;
        _audit = audit;
        _accountTokens = accountTokens;
        _logger = logger;
    }

    // Denetim kaydına yazılacak gerçek son kullanıcı IP'si; Web X-Client-Ip ile iletir.
    private string ClientIp => ClientIpResolver.Resolve(HttpContext);

    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

        // Süresi dolmuş kilit otomatik olarak geçersiz sayılır.
        var lockedOut = user?.LockoutEndsOn is DateTime until && until > DateTime.Now;

        // Kilitli hesapta parola doğrulaması hiç yapılmaz.
        var passwordOk = user is not null && !lockedOut
            && PasswordHasher.Verify(request.Password ?? "", user.PasswordHash);

        // Hesap yok / kilitli / parola yanlış / pasif / portal uyuşmuyor: hepsi aynı mesaj.
        if (user is null || lockedOut || !passwordOk || !user.Active
            || user.Role.ToString() != request.Portal)
        {
            // Sayaç yalnızca yanlış parola girildiğinde artar.
            if (user is not null && !lockedOut && !passwordOk)
            {
                user.FailedLoginCount++;

                if (user.FailedLoginCount >= MaxFailedLogins)
                {
                    user.LockoutEndsOn = DateTime.Now.Add(LockoutDuration);
                    user.FailedLoginCount = 0;

                    _logger.LogWarning(
                        "Account locked for {Minutes} minutes after {Max} failed attempts. UserId={UserId}",
                        LockoutDuration.TotalMinutes, MaxFailedLogins, user.Id);

                    await _audit.LogAsync(user.Id,
                        $"Account temporarily locked after {MaxFailedLogins} failed login attempts",
                        "Auth", ClientIp, success: false);
                }

                await _context.SaveChangesAsync();
            }

            await _audit.LogAsync(user?.Id, $"Failed login attempt ({request.Email})", "Auth", ClientIp, success: false);

            _logger.LogWarning("Failed login attempt for portal {Portal}. UserId={UserId}",
                request.Portal, user?.Id);

            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Giriş başarısız",
                Detail = GenericFailure
            });
        }

        // Damgası boş olan eski kayıtlarda ilk girişte üretilir.
        if (string.IsNullOrEmpty(user.SecurityStamp))
        {
            user.SecurityStamp = Guid.NewGuid().ToString("N");
        }

        var (token, expiresAt) = _tokens.CreateToken(user);

        user.LastActive = DateTime.Now;
        user.FailedLoginCount = 0;
        user.LockoutEndsOn = null;

        await _context.SaveChangesAsync();

        await _audit.LogAsync(user.Id, "Successful login", "Auth", ClientIp);

        _logger.LogInformation("Successful login. UserId={UserId} Portal={Portal}", user.Id, request.Portal);

        return Ok(new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = ToDto(user)
        });
    }

    // Self-servis Customer kaydı. Buradaki kontroller savunma amaçlı, Web zaten doğruluyor.
    // Login ile aynı şekilde JWT üretip döner.
    [AllowAnonymous]
    [EnableRateLimiting("register")]
    [HttpPost("register")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var name = (request.Name ?? "").Trim();
        var email = request.Email ?? "";
        var phone = request.Phone ?? "";
        var password = request.Password ?? "";

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Ad, e-posta ve telefon zorunludur." });
        }

        if (name.Length > InputLimits.Name || email.Length > InputLimits.Email || phone.Length > InputLimits.Phone)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bir veya daha fazla alan çok uzun." });
        }

        if (!PasswordPolicy.Validate(password, email, name, out var policyError))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = policyError });
        }

        if (await _context.Users.AnyAsync(u => u.Email == email))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu e-postaya sahip bir hesap zaten var." });
        }

        var user = new AppUser
        {
            Name = name,
            Email = email,
            Phone = phone,
            PasswordHash = PasswordHasher.Hash(password),
            Role = Role.Customer,
            Active = true,
            LastActive = DateTime.Now,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        await _audit.LogAsync(user.Id, "Account registered (self-service Customer)", "Auth", ClientIp);

        var (token, expiresAt) = _tokens.CreateToken(user);

        _logger.LogInformation("Self-service customer registration succeeded. UserId={UserId}", user.Id);

        return Ok(new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = ToDto(user)
        });
    }

    // Web'in çerez oturumu için periyodik kontrol: hesap pasife alındı mı,
    // SecurityStamp DB'de değişti mi.
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        if (!int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
        {
            return Unauthorized();
        }

        var tokenStamp = User.FindFirst("SecurityStamp")?.Value ?? "";

        var row = await _context.Users
            .Where(u => u.Id == userId)
            .Select(u => new { u.SecurityStamp, u.Active })
            .FirstOrDefaultAsync();

        if (row is null || !row.Active || row.SecurityStamp != tokenStamp)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Oturum artık geçerli değil",
                Detail = "Hesap pasif veya parola başka bir yerden değiştirilmiş olabilir."
            });
        }

        return Ok();
    }

    // Kendi şifresini değiştirme — rolden bağımsız. Stamp yenilendiği için yeni JWT döner,
    // yoksa çerezdeki eski token periyodik kontrolde geçersiz sayılırdı.
    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (!int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
        {
            return Unauthorized();
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return NotFound();
        }

        if (!PasswordHasher.Verify(request.CurrentPassword ?? "", user.PasswordHash))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Mevcut şifre hatalı." });
        }

        if (!PasswordPolicy.Validate(request.NewPassword, user.Email, user.Name, out var policyError))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = policyError });
        }

        user.PasswordHash = PasswordHasher.Hash(request.NewPassword);

        // Damga yenilenince diğer açık oturumlar geçersiz kalır.
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        // Başarılı şifre değişikliğinde giriş başarısızlıkları temizlenir.
        user.FailedLoginCount = 0;
        user.LockoutEndsOn = null;

        await _context.SaveChangesAsync();

        await _audit.LogAsync(user.Id, "Password changed (self-service)", "Auth", ClientIp);

        var (token, expiresAt) = _tokens.CreateToken(user);

        _logger.LogInformation("Password changed (self-service). UserId={UserId}", user.Id);

        return Ok(new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = ToDto(user)
        });
    }

    // Şifremi unuttum: yalnızca token üretir, e-postayı Web gönderir.
    // Hesap bulunamasa da 200 döner — hesap enumeration'a karşı.
    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ForgotPasswordResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

        ForgotPasswordResponse response;
        if (user is { Active: true })
        {
            var rawToken = await _accountTokens.IssueAsync(user.Id, AccountTokenPurpose.PasswordReset);
            response = new ForgotPasswordResponse { Issued = true, Token = rawToken, Email = user.Email, Name = user.Name };
        }
        else
        {
            response = new ForgotPasswordResponse { Issued = false };
        }

        await _audit.LogAsync(user?.Id, "Password reset requested", "Auth", ClientIp);

        return Ok(response);
    }

    // Token'ı tüketmeden doğrular, yalnızca görüntüleme için.
    [AllowAnonymous]
    [HttpGet("reset-token/validate")]
    [ProducesResponseType(typeof(ValidateResetTokenResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ValidateResetToken([FromQuery] string token, [FromQuery] AccountTokenPurpose purpose)
    {
        var valid = await _accountTokens.ValidateAsync(token, purpose);

        return Ok(new ValidateResetTokenResponse
        {
            Valid = valid != null,
            DisplayName = valid?.User?.Name
        });
    }

    // Token'ı yeniden doğrular ve tüketir. Geçersiz token veya politika ihlalinde de
    // 200 döner; sonuç HTTP durumunda değil gövdede taşınır.
    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("set-password")]
    [ProducesResponseType(typeof(SetPasswordResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetPassword(SetPasswordRequest request)
    {
        var valid = await _accountTokens.ValidateAsync(request.Token, request.Purpose);

        if (valid == null || valid.User == null)
        {
            return Ok(new SetPasswordResponse { Success = false, Invalid = true });
        }

        var user = valid.User;

        if (!PasswordPolicy.Validate(request.NewPassword, user.Email, user.Name, out var policyError))
        {
            return Ok(new SetPasswordResponse { Success = false, Invalid = false, DisplayName = user.Name, ErrorMessage = policyError });
        }

        user.PasswordHash = PasswordHasher.Hash(request.NewPassword);

        // Parola belirleme giriş başarısızlıklarını ve kilidi temizler.
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.FailedLoginCount = 0;
        user.LockoutEndsOn = null;

        if (request.Purpose == AccountTokenPurpose.Activation)
        {
            // Aktivasyon: hesap etkinleşir ve e-posta doğrulanmış sayılır.
            user.Active = true;
            user.EmailConfirmedOn = DateTime.Now;
        }

        valid.ConsumedOn = DateTime.Now;
        await _context.SaveChangesAsync();

        await _audit.LogAsync(user.Id,
            request.Purpose == AccountTokenPurpose.Activation
                ? "Password set via activation link"
                : "Password reset via email link",
            "Auth", ClientIp);

        _logger.LogInformation(
            "Password set via {Purpose} link. UserId={UserId}", request.Purpose, user.Id);

        return Ok(new SetPasswordResponse { Success = true });
    }

    // Çıkış denetim kaydı; çerezi Web kendisi kapatır.
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        if (int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
        {
            await _audit.LogAsync(userId, "Logout", "Auth", ClientIp);
        }

        return Ok();
    }

    // PasswordHash ve SecurityStamp bilerek dışarıda bırakılır.
    private static AuthenticatedUser ToDto(AppUser user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Role = user.Role.ToString(),
        EmployeeId = user.EmployeeId
    };
}
