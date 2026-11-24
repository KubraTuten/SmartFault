using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartFault.Web.Services;

namespace SmartFault.Web.Controllers;

// Adres autocomplete için ince proxy: sağlayıcı adresi ve API anahtarı sunucuda kalır.
// Anonim erişilebilir; autocomplete kapalıysa boş dizi döner.
[Route("geo")]
public class GeoController : Controller
{
    private readonly IGeocodingService _geocoding;

    public GeoController(IGeocodingService geocoding)
    {
        _geocoding = geocoding;
    }

    [HttpGet("suggest")]
    [EnableRateLimiting("geo-suggest")]
    public async Task<IActionResult> Suggest(string? q, CancellationToken ct)
    {
        var hits = await _geocoding.SuggestAsync(q, ct);
        return Json(hits.Select(h => new { label = h.Label, lat = h.Latitude, lng = h.Longitude }));
    }

    // Haritada işaretlenen konumu adrese çevirir; sağlayıcı erişilemezse { label: null } döner.
    [HttpGet("reverse")]
    [EnableRateLimiting("geo-suggest")]
    public async Task<IActionResult> Reverse(double? lat, double? lng, CancellationToken ct)
    {
        if (lat is not double latitude || lng is not double longitude
            || latitude is < -90 or > 90 || longitude is < -180 or > 180)
        {
            return Json(new { label = (string?)null });
        }

        var label = await _geocoding.ReverseGeocodeAsync(latitude, longitude, ct);
        return Json(new { label });
    }
}
