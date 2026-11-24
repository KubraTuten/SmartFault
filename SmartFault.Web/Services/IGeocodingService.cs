namespace SmartFault.Web.Services;

// Adres <-> koordinat çevirisi; sağlayıcı yapılandırılabilir, sonuçlar önbelleklenir.
// Dış servis hatası asla çağıranı bozmaz — hata durumunda null döner.
public interface IGeocodingService
{
    /* Serbest metin adresi coğrafi koordinata çevirir (ileri geocoding).
       Adres boşsa, sağlayıcı devre dışıysa veya çağrı başarısızsa null döner. */
    Task<GeoPoint?> GeocodeAsync(string? address, CancellationToken ct = default);

    /* Koordinatı okunabilir bir adrese çevirir (ters geocoding).
       Koordinat geçerli aralık dışıysa veya çağrı başarısızsa null döner. */
    Task<string?> ReverseGeocodeAsync(double latitude, double longitude, CancellationToken ct = default);

    // Adres önerileri (autocomplete); yalnızca AutocompleteEnabled true iken çalışır.
    Task<IReadOnlyList<GeoSuggestion>> SuggestAsync(string? query, CancellationToken ct = default);
}

/* Geocoding sonucu: WGS 84 koordinatı ve (varsa) sağlayıcının biçimlendirdiği adres. */
public record GeoPoint(double Latitude, double Longitude, string? FormattedAddress);

/* Autocomplete önerisi: gösterilecek etiket + o adrese ait koordinat. */
public record GeoSuggestion(string Label, double Latitude, double Longitude);
