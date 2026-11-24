using System.ComponentModel.DataAnnotations;
using System.Globalization;
using SmartFault.Web.Helpers;

namespace SmartFault.Web.Models.ViewModels.Shared;

// Guest ve Customer arıza bildiriminde kullanılan model.
public class ReportFaultVm : IValidatableObject
{
    [Required(ErrorMessage = "Kategori seçilmelidir.")]
    public string Category { get; set; } = "";

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(InputLimits.Description, ErrorMessage = "Açıklama çok uzun.")]
    public string Description { get; set; } = "";

    // Konum yoksa adres zorunlu, varsa boş bırakılabilir (ters-geocode doldurur).
    // Nullable olması örtük [Required]'ı devre dışı bırakıp zorunluluğu Validate'e taşır.
    [StringLength(InputLimits.Address, ErrorMessage = "Adres çok uzun.")]
    public string? Address { get; set; }

    [StringLength(InputLimits.Name, ErrorMessage = "İsim çok uzun.")]
    public string? ContactName { get; set; }

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(InputLimits.Phone, ErrorMessage = "Telefon numarası çok uzun.")]
    public string ContactPhone { get; set; } = "";

    // Telefon için ülke kodu (E.164 önekleri). Form henüz göndermezse +90 varsayılır.
    public string? CountryCode { get; set; } = PhoneNumber.DefaultDialCode;

    // Leaflet'ten gelen ham koordinat metni; JS hep "." ondalıklı yazdığı için
    // InvariantCulture ile parse edilir. Dokunulmadıysa boş kalır.
    public string? Latitude { get; set; }
    public string? Longitude { get; set; }

    public double? LatitudeValue => TryParseCoord(Latitude);
    public double? LongitudeValue => TryParseCoord(Longitude);

    private static double? TryParseCoord(string? raw)
        => double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    // Geçerli aralıkta bir Latitude + Longitude gönderilmiş mi.
    public bool HasValidPin =>
        LatitudeValue is double lat && LongitudeValue is double lng
        && lat is >= -90 and <= 90 && lng is >= -180 and <= 180;

    // Dropdown için kategori listesi controller tarafından doldurulur.
    public List<string> Categories { get; set; } = new();

    // İsteğe bağlı, en fazla 5 fotoğraf.
    public List<IFormFile>? Photos { get; set; }

    // Harita konumu yoksa zorunlu ve asgari uzunlukta; varsa boş bırakılabilir ama yazıldıysa yine asgari uzunluğa tabi.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var address = (Address ?? "").Trim();

        if (address.Length == 0)
        {
            if (!HasValidPin)
            {
                yield return new ValidationResult(
                    "Lütfen tam bir adres girin veya konumu haritada seçin.",
                    new[] { nameof(Address) });
            }
        }
        else if (address.Length < InputLimits.AddressMin)
        {
            yield return new ValidationResult(
                $"Lütfen en az {InputLimits.AddressMin} karakterlik tam bir adres girin — mahalle, cadde/sokak ve bina numarası.",
                new[] { nameof(Address) });
        }
    }
}
