using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services;

// Hesap oluşturma/parola sıfırlamanın tek noktası: pending hesap + token + e-posta bağlantısı.
// Düz parola asla üretilmez; SMTP yoksa bağlantı yöneticiye ekranda gösterilir.
public interface IAccountInvitationService
{
    /* Yeni hesap: pending durumda oluşturur (Active=false, kullanılamaz hash,
       EmailConfirmedOn=null), aktivasyon token'ı üretir, bağlantıyı e-postalar. */
    Task<InviteResult> InviteAsync(
        string name, string email, string phone, Role role, int? employeeId,
        int? invitedByUserId, string clientIp, CancellationToken ct = default);

    /* Hâlâ pending (hiç etkinleşmemiş) bir hesap için yeni bir aktivasyon token'ı
       üretir ve bağlantıyı tekrar e-postalar. */
    Task<InviteResult> ResendActivationAsync(
        int userId, int? byUserId, string clientIp, CancellationToken ct = default);

    /* Etkin bir hesap için parola sıfırlama token'ı üretir ve bağlantıyı e-postalar
       (yönetici tarafından başlatılan sıfırlama). */
    Task<InviteResult> SendPasswordResetAsync(
        int userId, int? byUserId, string clientIp, CancellationToken ct = default);
}

// Ok=true ve ActivationLinkForDisplay doluysa e-posta gönderilemedi, bağlantı ekranda gösterilir (yalnızca Development).
// Ok=false ve AccountCreated=true: hesap oluştu ama e-posta gitmedi; "Aktivasyon davetini yeniden gönder" ile tekrar denenir.
public record InviteResult(bool Ok, string Message, string? ActivationLinkForDisplay = null, bool AccountCreated = false)
{
    public static InviteResult Success(string message) => new(true, message);
    public static InviteResult WithLink(string message, string link) => new(true, message, link);
    public static InviteResult Fail(string message) => new(false, message);
    public static InviteResult SendFailed(string message) => new(false, message, AccountCreated: true);
}
