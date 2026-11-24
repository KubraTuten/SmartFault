using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace SmartFault.Web.Services;

// Nominatim uyumlu geocoding servisi. Her çağrı try/catch içinde, hata null döndürür.
// Sonuçlar önbelleklenir (Nominatim'in rate limitine uymak için).
public class GeocodingService : IGeocodingService
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<GeocodingService> _logger;
    private readonly GeocodingOptions _options;

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan NegativeCacheTtl = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan SuggestCacheTtl = TimeSpan.FromMinutes(10);
    private static readonly IReadOnlyList<GeoSuggestion> NoSuggestions = Array.Empty<GeoSuggestion>();

    public GeocodingService(
        HttpClient http,
        IMemoryCache cache,
        ILogger<GeocodingService> logger,
        IOptions<GeocodingOptions> options)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
        _options = options.Value;
    }

    private bool Disabled => !_options.Enabled
        || string.IsNullOrWhiteSpace(_options.BaseUrl)
        || _http.BaseAddress is null;

    private bool SuggestDisabled => Disabled || !_options.AutocompleteEnabled;

    private TimeSpan PositiveCacheTtl => TimeSpan.FromHours(Math.Clamp(_options.CacheHours, 1, 24 * 30));

    public async Task<GeoPoint?> GeocodeAsync(string? address, CancellationToken ct = default)
    {
        if (Disabled || string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        var query = address.Trim();
        var cacheKey = "geo:fwd:" + query.ToLowerInvariant();
        if (_cache.TryGetValue(cacheKey, out GeoPoint? cached))
        {
            return cached;
        }

        GeoPoint? result = null;
        try
        {
            // Tek en iyi eşleşme yeterli: limit=1. format=json hem Nominatim hem
            // LocationIQ tarafından desteklenir (LocationIQ jsonv2 kabul etmez).
            var url = $"search?q={Uri.EscapeDataString(query)}&format=json&limit=1{ApiKeyParam()}";
            using var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var hits = await JsonSerializer.DeserializeAsync<List<NominatimResult>>(stream, JsonOpts, ct);
            var hit = hits is { Count: > 0 } ? hits[0] : null;

            if (hit != null
                && double.TryParse(hit.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                && double.TryParse(hit.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon)
                && IsValidLat(lat) && IsValidLon(lon))
            {
                var formatted = string.IsNullOrWhiteSpace(hit.DisplayName) ? null : hit.DisplayName;
                result = new GeoPoint(lat, lon, formatted);
            }
        }
        catch (Exception ex)
        {
            // Geocoding başarısızlığı arıza bildirimini engellemez — yalnızca loglanır.
            _logger.LogWarning(ex, "Forward geocoding failed (provider {Provider}).", _options.Provider);
        }

        _cache.Set(cacheKey, result, result != null ? PositiveCacheTtl : NegativeCacheTtl);
        return result;
    }

    public async Task<string?> ReverseGeocodeAsync(double latitude, double longitude, CancellationToken ct = default)
    {
        if (Disabled || !IsValidLat(latitude) || !IsValidLon(longitude))
        {
            return null;
        }

        var lat = latitude.ToString("0.#####", CultureInfo.InvariantCulture);
        var lon = longitude.ToString("0.#####", CultureInfo.InvariantCulture);
        var cacheKey = $"geo:rev:{lat},{lon}";
        if (_cache.TryGetValue(cacheKey, out string? cached))
        {
            return cached;
        }

        string? result = null;
        try
        {
            var url = $"reverse?lat={lat}&lon={lon}&format=json&accept-language=tr{ApiKeyParam()}";
            using var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var hit = await JsonSerializer.DeserializeAsync<NominatimResult>(stream, JsonOpts, ct);

            if (hit != null && !string.IsNullOrWhiteSpace(hit.DisplayName))
            {
                result = hit.DisplayName;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reverse geocoding failed (provider {Provider}).", _options.Provider);
        }

        _cache.Set(cacheKey, result, result != null ? PositiveCacheTtl : NegativeCacheTtl);
        return result;
    }

    public async Task<IReadOnlyList<GeoSuggestion>> SuggestAsync(string? query, CancellationToken ct = default)
    {
        if (SuggestDisabled || string.IsNullOrWhiteSpace(query))
        {
            return NoSuggestions;
        }

        var q = query.Trim();
        if (q.Length < 4)
        {
            // Çok kısa sorgular hem gürültülü hem sağlayıcı kotasını boşa harcar.
            return NoSuggestions;
        }

        var cacheKey = "geo:sug:" + q.ToLowerInvariant();
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<GeoSuggestion>? cached) && cached != null)
        {
            return cached;
        }

        IReadOnlyList<GeoSuggestion> result = NoSuggestions;
        try
        {
            var url = $"search?q={Uri.EscapeDataString(q)}&format=json&limit=5&dedupe=1&accept-language=tr{ApiKeyParam()}";
            using var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var hits = await JsonSerializer.DeserializeAsync<List<NominatimResult>>(stream, JsonOpts, ct);

            if (hits is { Count: > 0 })
            {
                var list = new List<GeoSuggestion>(hits.Count);
                foreach (var hit in hits)
                {
                    if (!string.IsNullOrWhiteSpace(hit.DisplayName)
                        && double.TryParse(hit.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                        && double.TryParse(hit.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon)
                        && IsValidLat(lat) && IsValidLon(lon))
                    {
                        list.Add(new GeoSuggestion(hit.DisplayName!, lat, lon));
                    }
                }
                result = list;
            }
        }
        catch (Exception ex)
        {
            // Autocomplete başarısızlığı sessizce yutulur — adres alanı düz metin
            // olarak çalışmaya devam eder.
            _logger.LogWarning(ex, "Address autocomplete failed (provider {Provider}).", _options.Provider);
        }

        _cache.Set(cacheKey, result, SuggestCacheTtl);
        return result;
    }

    // Anahtarlı sağlayıcılar anahtarı query string'de bekler; Nominatim'de boş kalır.
    private string ApiKeyParam()
        => string.IsNullOrWhiteSpace(_options.ApiKey)
            ? string.Empty
            : $"&key={Uri.EscapeDataString(_options.ApiKey)}";

    private static bool IsValidLat(double value) => value is >= -90 and <= 90;

    private static bool IsValidLon(double value) => value is >= -180 and <= 180;

    // Nominatim /search ve /reverse yanıtlarından yalnızca ihtiyaç duyulan alanlar.
    private sealed class NominatimResult
    {
        [JsonPropertyName("lat")]
        public string? Lat { get; set; }

        [JsonPropertyName("lon")]
        public string? Lon { get; set; }

        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }
}
