using SmartFault.Api.Enums;

namespace SmartFault.Api.Services;

// Bildirim gönderme arayüzü.
public interface INotificationService
{
    Task NotifyUserAsync(int userId, string kind, string title, string body, string? targetUrl = null);
    Task NotifyRoleAsync(Role role, string kind, string title, string body, string? targetUrl = null);
}
