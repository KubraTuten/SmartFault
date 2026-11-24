using SmartFault.Web.Models;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services;

// Kesintilerin zaman penceresine göre sınıflandırılması; ekip atama uçları API'ye taşındı.
public interface IOutageService
{
    // Şu anki durumu takvimden hesaplar; Cancelled/Completed operatör iradesi, diğerleri türetilir.
    OutageBucket Classify(PlannedOutage outage, DateTime now);

    /* Yukarıdakiyle aynı kural, ama entity yerine ham alanlarla — API'den
       gelen OutageApiModel gibi entity olmayan kaynaklar için. */
    OutageBucket Classify(OutageStatus status, DateTime startsOn, DateTime endsOn, DateTime now);
}

// Kesintinin hangi listede görüneceği; Status operatör iradesi, bucket "şu an ne durumda".
public enum OutageBucket
{
    Active,
    Upcoming,
    Completed,
    Cancelled
}
