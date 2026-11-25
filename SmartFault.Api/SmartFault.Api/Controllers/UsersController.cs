using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;
using SmartFault.Api.Helpers;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Kullanıcı hesabı yönetimi. E-posta gönderimi ve link kurma bilerek Web'de kaldı.
[Authorize(Roles = "Operations")]
[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private const int PageSize = 10;

    // Türkçe karakterler için aksan duyarsız arama.
    private const string SearchCollation = "Latin1_General_CI_AI";

    private readonly SmartFaultDbContext _context;
    private readonly IAuditService _audit;
    private readonly IAccountTokenService _accountTokens;
    private readonly ILogger<UsersController> _logger;

    public UsersController(
        SmartFaultDbContext context, IAuditService audit,
        IAccountTokenService accountTokens, ILogger<UsersController> logger)
    {
        _context = context;
        _audit = audit;
        _accountTokens = accountTokens;
        _logger = logger;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    private string ClientIp => ClientIpResolver.Resolve(HttpContext);

    // Kullanıcıları arama, rol ve aktiflik durumuna göre filtreler ve sayfalar.
    [HttpGet]
    public async Task<IActionResult> GetAll(string? q, Role? role, bool? active, int page = 1)
    {
        var query = _context.Users.AsQueryable();

        var term = q?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(u =>
                EF.Functions.Collate(u.Name, SearchCollation).Contains(term)
                || EF.Functions.Collate(u.Email, SearchCollation).Contains(term)
                || EF.Functions.Collate(u.Phone, SearchCollation).Contains(term));
        }

        if (role is Role wantedRole)
        {
            query = query.Where(u => u.Role == wantedRole);
        }

        if (active is bool wantedActive)
        {
            query = query.Where(u => u.Active == wantedActive);
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderBy(u => u.Name)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(u => new UserListItem
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                Role = u.Role.ToString(),
                Active = u.Active,
                EmailConfirmedOn = u.EmailConfirmedOn,
                LastActive = u.LastActive
            })
            .ToListAsync();

        return Ok(new PagedUsersResponse { Items = items, Page = page, TotalPages = totalPages, TotalCount = total });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Edit(int id, EditUserRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Ad ve e-posta zorunludur." });
        }

        var name = request.Name.Trim();

        if (name.Length > InputLimits.Name)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = $"Ad en fazla {InputLimits.Name} karakter olabilir." });
        }

        if (!new EmailAddressAttribute().IsValid(request.Email) || request.Email.Length > InputLimits.Email)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Lütfen geçerli bir e-posta adresi girin." });
        }

        if (await _context.Users.AnyAsync(u => u.Email == request.Email && u.Id != id))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu e-postayı başka bir hesap kullanıyor." });
        }

        user.Name = name;
        user.Email = request.Email;
        user.Role = request.Role;

        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId, $"Kullanıcı düzenlendi: {request.Email} (Id {id})", "Users", ClientIp);

        return Ok(new UserWriteResponse { Id = user.Id });
    }

    [HttpPost("{id}/toggle-active")]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        // Hiç etkinleşmemiş hesap "enable" ile açılmaz; yönetici daveti yeniden göndermeli.
        if (!user.Active && user.EmailConfirmedOn == null && user.LastActive == null)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Bu hesap henüz etkinleştirilmedi — etkinleştirmek yerine \"Daveti yeniden gönder\"i kullanın."
            });
        }

        // Pasifleştirme, kendini veya son etkin Operations hesabını dışarıda bırakamaz.
        if (user.Active && await WouldLockOutOperationsAsync(user))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = user.Id == CurrentUserId
                    ? "Kendi hesabınızı pasifleştiremezsiniz."
                    : "Son etkin Operasyon hesabını pasifleştiremezsiniz."
            });
        }

        user.Active = !user.Active;
        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId, $"Kullanıcı {(user.Active ? "etkinleştirildi" : "pasifleştirildi")}: {user.Email}", "Users", ClientIp);

        return Ok(new UserWriteResponse { Id = user.Id });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        if (await WouldLockOutOperationsAsync(user))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = user.Id == CurrentUserId
                    ? "Kendi hesabınızı silemezsiniz."
                    : "Son etkin Operasyon hesabını silemezsiniz."
            });
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId, $"Kullanıcı silindi: {user.Email}", "Users", ClientIp);

        return Ok();
    }

    // Pending hesap oluşturur (Active=false, kullanılamaz hash) ve aktivasyon token'ı döner.
    [HttpPost("invite")]
    [ProducesResponseType(typeof(AdminTokenIssuedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Invite(InviteUserRequest request)
    {
        // Baştaki/sondaki boşluk avatar baş harfi üretimini bozduğu için temizlenir.
        var name = (request.Name ?? "").Trim();
        var email = request.Email ?? "";

        if (await _context.Users.AnyAsync(u => u.Email == email))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu e-postaya sahip bir hesap zaten var." });
        }

        if (!PhoneNumber.TryNormalize(null, request.Phone, out var phone, out var phoneError))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = phoneError });
        }

        if (request.Role == Role.Field)
        {
            if (request.EmployeeId is null)
            {
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Field kullanıcıları bir personel (Employee) kaydına bağlanmalıdır." });
            }

            if (await _context.Users.AnyAsync(u => u.EmployeeId == request.EmployeeId))
            {
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu personel kaydı zaten başka bir login hesabına bağlı." });
            }
        }

        var user = new AppUser
        {
            Name = name,
            Email = email,
            Phone = phone,
            Role = request.Role,
            Active = false,               // aktivasyon bağlantısı tamamlanınca true olur
            LastActive = null,
            EmailConfirmedOn = null,
            EmployeeId = request.Role == Role.Field ? request.EmployeeId : null,
            // Kullanılamaz rastgele hash: hesaba yalnızca aktivasyon bağlantısıyla girilir.
            PasswordHash = PasswordHasher.Hash(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)))
        };

        _context.Users.Add(user);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Failed to create pending user account (Role={Role}).", request.Role);
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Hesap oluşturulamadı — e-posta az önce alınmış olabilir. Lütfen tekrar deneyin." });
        }

        var response = await IssueAndLogAsync(user, AccountTokenPurpose.Activation, $"Kullanıcı davet edildi: {email} ({RoleLabel(request.Role)})");
        return Ok(response);
    }

    // Hâlâ pending (hiç etkinleşmemiş) bir hesap için yeni bir aktivasyon token'ı üretir.
    [HttpPost("{id}/resend-invitation")]
    [ProducesResponseType(typeof(AdminTokenIssuedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResendInvitation(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        if (user.Active || user.EmailConfirmedOn != null)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu hesap zaten etkin — bunun yerine Şifre Sıfırla'yı kullanın." });
        }

        var response = await IssueAndLogAsync(user, AccountTokenPurpose.Activation, $"Davet yeniden gönderildi: {user.Email}");
        return Ok(response);
    }

    // Etkin hesaba sıfırlama, hiç etkinleşmemiş hesaba aktivasyon token'ı üretilir.
    [HttpPost("{id}/send-password-reset")]
    [ProducesResponseType(typeof(AdminTokenIssuedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendPasswordReset(int id, SendPasswordResetRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        // Pending hesapta davet yeniden gönderilir; bu dal SMTP yapılandırmasına bakmaz.
        if (!user.Active && user.EmailConfirmedOn == null)
        {
            var activationResponse = await IssueAndLogAsync(user, AccountTokenPurpose.Activation, $"Davet yeniden gönderildi: {user.Email}");
            return Ok(activationResponse);
        }

        if (!request.EmailConfigured)
        {
            // Sıfırlama bağlantısını ekranda göstermeyiz; düz parola da göstermeyiz.
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Giden e-posta yapılandırılmadığı için bir sıfırlama bağlantısı gönderilemez. Önce SMTP'yi (E-posta ayarları) yapılandırın."
            });
        }

        var response = await IssueAndLogAsync(user, AccountTokenPurpose.PasswordReset, $"Yönetici parola sıfırlama bağlantısı gönderdi: {user.Email}");
        return Ok(response);
    }

    // Üç ucun ortak adımı: token üret, denetim kaydı yaz, yanıtı kur.
    private async Task<AdminTokenIssuedResponse> IssueAndLogAsync(AppUser user, AccountTokenPurpose purpose, string auditMessage)
    {
        var rawToken = await _accountTokens.IssueAsync(user.Id, purpose);
        await _audit.LogAsync(CurrentUserId, auditMessage, "Users", ClientIp);

        return new AdminTokenIssuedResponse
        {
            Token = rawToken,
            Email = user.Email,
            Name = user.Name,
            Purpose = purpose.ToString()
        };
    }

    // Denetim kaydındaki rol adı.
    private static string RoleLabel(Role role) => role switch
    {
        Role.Operations => "Operasyon",
        Role.Field => "Saha",
        Role.Customer => "Müşteri",
        _ => role.ToString()
    };

    // Kendi hesabı mı, yoksa geriye etkin Operations hesabı kalmıyor mu?
    private async Task<bool> WouldLockOutOperationsAsync(AppUser user)
    {
        if (user.Id == CurrentUserId)
        {
            return true;
        }

        if (user.Role != Role.Operations || !user.Active)
        {
            return false;
        }

        var otherActiveOps = await _context.Users
            .AnyAsync(u => u.Role == Role.Operations && u.Active && u.Id != user.Id);

        return !otherActiveOps;
    }
}
