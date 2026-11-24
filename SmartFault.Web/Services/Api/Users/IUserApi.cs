using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Kullanıcı (AppUser) uç noktaları; davet/e-posta gönderimi AccountInvitationService'te kalır.
public interface IUserApi
{
    Task<PagedUsersApiModel?> GetAllAsync(
        string token, string? q, Role? role, bool? active, int page, CancellationToken ct = default);

    Task<UserWriteResult> EditAsync(string token, int id, EditUserRequest request, CancellationToken ct = default);

    Task<UserWriteResult> ToggleActiveAsync(string token, int id, CancellationToken ct = default);

    Task<UserWriteResult> DeleteAsync(string token, int id, CancellationToken ct = default);

    // clientIp: gerçek son kullanıcı IP'si; API bu başlıktan okur, yoksa Web sunucusunun adresi loglanırdı.
    Task<AdminIssueResult> InviteAsync(string token, InviteUserRequest request, string clientIp, CancellationToken ct = default);

    Task<AdminIssueResult> ResendInvitationAsync(string token, int id, string clientIp, CancellationToken ct = default);

    Task<AdminIssueResult> SendPasswordResetAsync(
        string token, int id, bool emailConfigured, string clientIp, CancellationToken ct = default);
}

public enum AdminIssueOutcome
{
    Issued,
    NotFound,
    Fail,
    ServiceUnavailable
}

// Invite/ResendInvitation/SendPasswordReset'in ortak sonucu. Token/Email/Name/
// Purpose yalnızca Issued durumunda doludur.
public class AdminIssueResult
{
    public AdminIssueOutcome Outcome { get; private init; }
    public string? Token { get; private init; }
    public string? Email { get; private init; }
    public string? Name { get; private init; }
    public string? Purpose { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static AdminIssueResult Issued(string token, string email, string name, string purpose) =>
        new() { Outcome = AdminIssueOutcome.Issued, Token = token, Email = email, Name = name, Purpose = purpose };
    public static AdminIssueResult NotFoundResult() => new() { Outcome = AdminIssueOutcome.NotFound };
    public static AdminIssueResult Fail(string message) => new() { Outcome = AdminIssueOutcome.Fail, ErrorMessage = message };
    public static AdminIssueResult ServiceUnavailable() => new() { Outcome = AdminIssueOutcome.ServiceUnavailable };
}
