namespace SmartFault.Web.Services.Api;

// Eski entity ile aynı alan adlarını taşır; view'larda @model dışında değişiklik gerekmedi.
public class NotificationApiModel
{
    public int Id { get; set; }
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool Read { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? TargetUrl { get; set; }
}

// GetAllAsync'in dış zarfı.
public class NotificationsApiModel
{
    public List<NotificationApiModel> Items { get; set; } = new();
    public int UnreadCount { get; set; }
}

// POST /api/notifications/{id}/open yanıtı.
public class NotificationOpenResponse
{
    public string? TargetUrl { get; set; }
}
