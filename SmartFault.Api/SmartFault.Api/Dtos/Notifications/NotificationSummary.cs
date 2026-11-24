namespace SmartFault.Api.Dtos;

// Tek bildirim. UserId/TargetRole yok — bunlar yalnızca sunucudaki sahiplik sorgusu için.
public class NotificationSummary
{
    public int Id { get; set; }
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool Read { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? TargetUrl { get; set; }
}

// GetAll dış zarfı. UnreadCount ayrı taşınır: limit liste satırlarını kısıtlayabilir ama
// rozet gerçek okunmamış sayısını göstermeli.
public class NotificationsResponse
{
    public List<NotificationSummary> Items { get; set; } = new();
    public int UnreadCount { get; set; }
}

// Yönlendirmenin kendisi Web'in işi; API yalnızca hedef URL'i döner.
public class NotificationOpenResponse
{
    public string? TargetUrl { get; set; }
}
