using System.Text.RegularExpressions;

namespace SmartFault.Api.Helpers;

// Arıza kimliği ve fotoğraf adresleri Web'de üretilir; API bunları biçim olarak doğrular.
public static class FaultInputValidator
{
    // Tek istekte en fazla; arıza başına toplam sınır ayrı.
    public const int MaxPhotos = 5;
    public const int MaxPhotosPerFault = 20;

    private static readonly Regex FaultIdPattern = new(@"^FLT-[0-9A-F]{8}$", RegexOptions.CultureInvariant);

    // /uploads/faults/{faultId}/{32 onaltılık}.{uzantı} — faultId ayrıca istekteki kimlikle karşılaştırılır.
    private static readonly Regex PhotoUrlPattern = new(
        @"^/uploads/faults/(?<faultId>FLT-[0-9A-F]{8})/[0-9a-f]{32}\.(jpg|jpeg|png|webp)$",
        RegexOptions.CultureInvariant);

    public static bool IsValidFaultId(string? id)
        => id is not null && FaultIdPattern.IsMatch(id);

    // Geçerliyse null, değilse hata mesajı döner.
    public static string? ValidatePhotoUrls(string faultId, IReadOnlyList<string>? urls)
    {
        if (urls is null || urls.Count == 0)
        {
            return null;
        }

        if (urls.Count > MaxPhotos)
        {
            return $"En fazla {MaxPhotos} fotoğraf eklenebilir.";
        }

        foreach (var url in urls)
        {
            var match = url is null ? null : PhotoUrlPattern.Match(url);
            if (match is null || !match.Success || match.Groups["faultId"].Value != faultId)
            {
                return "Geçersiz fotoğraf adresi.";
            }
        }

        return null;
    }
}
