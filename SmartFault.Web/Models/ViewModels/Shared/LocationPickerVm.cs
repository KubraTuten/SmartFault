namespace SmartFault.Web.Models.ViewModels.Shared;

// Leaflet konum seçici modeli; kullanıcı dokunmazsa alanlar boş kalır ve adres geocode edilir.
public class LocationPickerVm
{
    public string LatFieldName { get; set; } = "Latitude";
    public string LngFieldName { get; set; } = "Longitude";

    // Doğrulama sonrası formu yeniden gösterirken işaretçiyi geri koymak için.
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    // Henüz seçim yokken haritanın açılış görünümü. Türkiye geneli.
    public double DefaultLat { get; set; } = 39.0;
    public double DefaultLng { get; set; } = 35.0;
    public int DefaultZoom { get; set; } = 5;

    public string Label { get; set; } = "Pin the Location (optional)";
    public string HelpText { get; set; } =
        "Click the map or use “Use my location”. If you skip this, we’ll locate the fault from the address you typed.";

    // Adres autocomplete'in bağlanacağı adres <input> id'si; null ise autocomplete çalışmaz.
    public string? AddressInputId { get; set; }
}
