namespace SmartFault.Api.Enums;

// DB'de metin olarak saklanır; Web'deki aynı enum ile birebir aynı olmalı.
// Aktif/Yaklaşan/Geçmiş ayrımı bu enum'dan değil, StartsOn/EndsOn'dan hesaplanır.
public enum OutageStatus
{
    Scheduled,
    InProgress,
    Completed,
    Cancelled
}
