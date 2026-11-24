namespace SmartFault.Web.Models;

// İş emrine düşülen günlük notu; artık her not ayrı kayıt (eskiden tek metinde birleşiyordu).
// WorkOrder.Notes kaldırılmadı, o yalnızca ilk sevk talimatını taşır.
public class WorkOrderNote
{
    public int Id { get; set; }

    public string WorkOrderId { get; set; } = "";
    public WorkOrder? WorkOrder { get; set; }

    // Notu yazan kullanıcı. Kullanıcı silinirse not korunur, alan null olur.
    public int? AuthorUserId { get; set; }

    // Yazarın adı ve ekibinin anlık kaydı; kişi sonradan değişse de not "kim yazdı" bilgisini korur.
    public string AuthorName { get; set; } = "";
    public string Team { get; set; } = "";

    public string Body { get; set; } = "";
    public DateTime CreatedOn { get; set; }
}
