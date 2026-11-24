namespace SmartFault.Web.Models.Enums;

// Operatörün belirlediği durum. Aktif/Yaklaşan/Geçmiş ayrımı bu enum'dan değil,
// StartsOn/EndsOn'dan hesaplanır.
public enum OutageStatus
{
    Scheduled,
    InProgress,
    Completed,
    Cancelled
}
