using SmartFault.Web.Models;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services;

// Ekip atama/tamamlama akışı SmartFault.Api'de; geriye yalnızca DB'ye hiç
// dokunmayan Classify kaldığı için SmartFaultDbContext bağımlılığı da yok.
public class OutageService : IOutageService
{
    public OutageBucket Classify(PlannedOutage outage, DateTime now)
        => Classify(outage.Status, outage.StartsOn, outage.EndsOn, now);

    // Sınıflandırma kuralı entity ve API modeli için aynı olmalı; gövde burada, entity yolu buna yönlenir.
    public OutageBucket Classify(OutageStatus status, DateTime startsOn, DateTime endsOn, DateTime now)
    {
        // Operatörün açık iradesi zaman penceresini ezer: iptal edilmiş bir kesinti
        // takvimde "şu an aktif" görünse bile aktif değildir.
        if (status == OutageStatus.Cancelled)
        {
            return OutageBucket.Cancelled;
        }

        if (status == OutageStatus.Completed)
        {
            return OutageBucket.Completed;
        }

        // Kalan durumlar (Scheduled / InProgress) için takvim penceresi belirleyici.
        // Böylece operatör "Completed" işaretlemeyi unutsa bile liste bayatlamaz.
        if (now < startsOn)
        {
            return OutageBucket.Upcoming;
        }

        return now <= endsOn ? OutageBucket.Active : OutageBucket.Completed;
    }
}
