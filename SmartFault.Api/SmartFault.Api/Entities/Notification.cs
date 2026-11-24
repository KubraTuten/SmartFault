using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// Bildirim. UserId doğrudan kişiye, TargetRole role-wide bildirimlerde dolu.
public class Notification
{
    public int Id { get; set; }
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool Read { get; set; }
    public DateTime CreatedAt { get; set; }

    public int? UserId { get; set; }
    public Role? TargetRole { get; set; }
    public string? TargetUrl { get; set; }
}
