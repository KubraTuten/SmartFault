using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Controllers;

// Bildirim okuma; yazma tarafı NotificationService'te.
[Authorize]
[ApiController]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly SmartFaultDbContext _context;

    public NotificationsController(SmartFaultDbContext context)
    {
        _context = context;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    // Operations kendi bildirimlerine ek olarak role-wide bildirimleri de görür.
    [HttpGet]
    public async Task<IActionResult> GetAll(int limit = 20)
    {
        if (CurrentUserId is not int userId)
        {
            return Unauthorized();
        }

        var isOperations = User.FindFirst(ClaimTypes.Role)?.Value == Role.Operations.ToString();

        var query = _context.Notifications
            .Where(n => n.UserId == userId || (isOperations && n.TargetRole == Role.Operations));

        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(limit)
            .Select(n => new NotificationSummary
            {
                Id = n.Id,
                Kind = n.Kind,
                Title = n.Title,
                Body = n.Body,
                Read = n.Read,
                CreatedAt = n.CreatedAt,
                TargetUrl = n.TargetUrl
            })
            .ToListAsync();

        var unread = await query.CountAsync(n => !n.Read);

        return Ok(new NotificationsResponse { Items = items, UnreadCount = unread });
    }

    // Sahiplik: bana ait veya role-wide + rolüm eşleşiyor; değilse 404.
    // Yönlendirmenin kendisi Web'de kalır.
    [HttpPost("{id}/open")]
    public async Task<IActionResult> Open(int id)
    {
        if (CurrentUserId is not int userId)
        {
            return Unauthorized();
        }

        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;

        var notification = await _context.Notifications.FirstOrDefaultAsync(n => n.Id == id);
        if (notification is null)
        {
            return NotFound();
        }

        var isOwner = notification.UserId == userId;
        var isRoleMatch = notification.UserId == null && notification.TargetRole != null
            && notification.TargetRole.ToString() == roleClaim;

        if (!isOwner && !isRoleMatch)
        {
            return NotFound();
        }

        if (!notification.Read)
        {
            notification.Read = true;
            await _context.SaveChangesAsync();
        }

        return Ok(new NotificationOpenResponse { TargetUrl = notification.TargetUrl });
    }
}
