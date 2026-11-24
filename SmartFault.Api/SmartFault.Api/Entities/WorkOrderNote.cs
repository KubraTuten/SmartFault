namespace SmartFault.Api.Entities;

// İş emrine düşülen akan günlük notu; WorkOrder.Notes (sevk talimatı) farklı bir alandır.
public class WorkOrderNote
{
    public int Id { get; set; }

    public string WorkOrderId { get; set; } = "";
    public WorkOrder? WorkOrder { get; set; }

    // Kullanıcı silinirse not korunur; AuthorName anlık kaydı taşıdığı için navigasyon yok.
    public int? AuthorUserId { get; set; }

    public string AuthorName { get; set; } = "";
    public string Team { get; set; } = "";

    public string Body { get; set; } = "";
    public DateTime CreatedOn { get; set; }
}
