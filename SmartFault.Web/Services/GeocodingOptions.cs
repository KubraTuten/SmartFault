namespace SmartFault.Web.Services;

// "Geocoding" bölümünden bağlanır; API anahtarı gerekirse ortam değişkeniyle verilir.
public class GeocodingOptions
{
    public const string SectionName = "Geocoding";

    /* Bilgi amaçlı; hangi sağlayıcının kullanıldığını belirtir (ör. "Nominatim").
       Loglarda görünür; davranışı değiştirmez. */
    public string Provider { get; set; } = "Nominatim";

    /* Nominatim uyumlu API kök adresi (ör. https://nominatim.openstreetmap.org).
       Boş bırakılırsa servis devre dışı sayılır ve hiç dış çağrı yapılmaz. */
    public string BaseUrl { get; set; } = "";

    /* Anahtarlı bir sağlayıcı kullanılırsa query string'e eklenir; public
       Nominatim için boş kalır. Değeri ortam değişkeninden gelir, bu dosyadan değil. */
    public string ApiKey { get; set; } = "";

    /* Nominatim kullanım şartı: her istek uygulamayı tanımlayan bir User-Agent
       taşımalıdır. Genel amaçlı HTTP kütüphanesi User-Agent'ı kabul edilmez. */
    public string UserAgent { get; set; } = "SmartFault/1.0";

    /* false ise hiç dış çağrı yapılmaz; tüm metotlar doğrudan null döner. */
    public bool Enabled { get; set; } = true;

    // Autocomplete yalnızca bu true iken çalışır; public Nominatim'i yasakladığı için
    // anahtarlı bir sağlayıcı gerekir. Kapalıysa boş liste döner.
    public bool AutocompleteEnabled { get; set; } = false;

    /* Tek bir isteğin zaman aşımı (saniye). 1–30 aralığına sıkıştırılır. */
    public int TimeoutSeconds { get; set; } = 5;

    /* Başarılı sonuçların bellekte önbekleneceği süre (saat).
       Başarısız (null) sonuçlar sabit 10 dakika önbeklenir. */
    public int CacheHours { get; set; } = 24;
}
