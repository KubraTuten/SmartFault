using SmartFault.Web.Helpers;

namespace SmartFault.Web.Models.ViewModels.Shared;

// _PhoneField partial'ının modeli. Ülke kodu seçicisi + ulusal numara kutusu üretir;
// form gönderiminde iki alan post eder: NumberName ve CountryName.
// Backend tarafında PhoneNumber.TryNormalize(countryCode, number, ...) ile eşleşir.
public class PhoneFieldVm
{
    // Ulusal numara input'unun form alan adı (örn. "ContactPhone", "phone").
    public string NumberName { get; set; } = "phone";

    // Ülke kodu select'inin form alan adı. Controller'lar bu adı "countryCode" bekliyor.
    public string CountryName { get; set; } = "countryCode";

    // Önceden seçili ülke kodu (örn. düzenleme formunda mevcut numaradan).
    public string DialCode { get; set; } = PhoneNumber.DefaultDialCode;

    // Önceden dolu ulusal numara (düzenleme formları için).
    public string? Number { get; set; }

    public string Label { get; set; } = "Telefon";
    public bool Required { get; set; } = true;

    // Kayıtlı E.164 değerinden ülke kodu + ulusal numarayı ayırıp doldurur.
    public static PhoneFieldVm FromStored(string numberName, string? storedE164, string label = "Phone", bool required = true)
    {
        var (dial, national) = PhoneNumber.Split(storedE164);
        return new PhoneFieldVm
        {
            NumberName = numberName,
            DialCode = dial,
            Number = national,
            Label = label,
            Required = required
        };
    }
}
