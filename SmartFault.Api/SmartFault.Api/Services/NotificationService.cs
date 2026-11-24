using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Services;

public class NotificationService : INotificationService
{
    private readonly SmartFaultDbContext _context;

    public NotificationService(SmartFaultDbContext context)
    {
        _context = context;
    }

    public async Task NotifyUserAsync(int userId, string kind, string title, string body, string? targetUrl = null)
    {
        _context.Notifications.Add(new Notification
        {
            UserId = userId,
            Kind = kind,
            Title = title,
            Body = body,
            CreatedAt = DateTime.Now,
            Read = false,
            TargetUrl = targetUrl
        });

        await _context.SaveChangesAsync();
    }

    public async Task NotifyRoleAsync(Role role, string kind, string title, string body, string? targetUrl = null)
    {
        _context.Notifications.Add(new Notification
        {
            TargetRole = role,
            Kind = kind,
            Title = title,
            Body = body,
            CreatedAt = DateTime.Now,
            Read = false,
            TargetUrl = targetUrl
        });

        await _context.SaveChangesAsync();
    }
}
