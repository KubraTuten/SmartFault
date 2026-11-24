using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Models;

// Planlı elektrik kesintisi; Fault'tan tamamen ayrı, FK ilişkisi yok. Yalnızca Operations yönetir.
public class PlannedOutage
{
    public string Id { get; set; } = "";           // ör. OUT-1A2B3C4D

    // Etkilenen bölge: serbest metin (ilçe/mahalle/cadde). İlçe tablosu kaldırıldı.
    public string Area { get; set; } = "";

    // Gerçek başlangıç/bitiş zamanları; eski serbest metin pencereyle aktif/yaklaşan hesaplanamıyordu.
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }

    // Müşteriye gösterilen açıklama. İç operasyon detayı buraya YAZILMAZ.
    public string PublicDescription { get; set; } = "";

    // Yalnızca Operations'ın gördüğü not; müşteri portalına asla çıkmaz.
    public string? InternalNote { get; set; }

    public OutageStatus Status { get; set; } = OutageStatus.Scheduled;

    // İptal, silme değildir: kayıt korunur ve müşteriye "Cancelled" olarak gösterilir.
    public DateTime? CancelledOn { get; set; }
    public string? CancellationReason { get; set; }

    public DateTime CreatedOn { get; set; }

    // Kaydı oluşturan Operations kullanıcısı. Kullanıcı silinirse kesinti korunur.
    public int? CreatedByUserId { get; set; }

    // Kesintiye görevlendirilen saha ekipleri (aktif + geçmiş).
    public List<OutageAssignment> Assignments { get; set; } = new();
}
