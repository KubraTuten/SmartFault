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

    public string Label { get; set; } = "Konumu Haritada İşaretleyin (isteğe bağlı)";
    public string HelpText { get; set; } =
        "Haritaya tıklayın ya da “Konumumu kullan” düğmesine basın. Bu adımı atlarsanız arızanın konumu yazdığınız adresten bulunur.";

    // Adres autocomplete'in bağlanacağı adres <input> id'si; null ise autocomplete çalışmaz.
    public string? AddressInputId { get; set; }
}
