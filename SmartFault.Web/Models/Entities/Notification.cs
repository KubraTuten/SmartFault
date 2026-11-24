using SmartFault.Web.Models.Enums;
namespace SmartFault.Web.Models;

public class Notification
{
    public int Id { get; set; }
    public string Kind { get; set; } = "";         // _NotificationItem içindeki ikon/tarz
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool Read { get; set; }

    // Bildirimin oluşturulma zamanı; "5m ago" gibi süreler view'da hesaplanır.
    public DateTime CreatedAt { get; set; }

    // Belirli kullanıcıya ait bildirim; null ise TargetRole ile belirlenir.
    public int? UserId { get; set; }
    public AppUser? User { get; set; }

    // Bildirimin ait olduğu portal/rol. İkisi de null ise sistem genelidir.
    public Role? TargetRole { get; set; }

    // Bildirime tıklanınca açılacak sayfa; null ise sadece okundu işaretlenir.
    public string? TargetUrl { get; set; }
}