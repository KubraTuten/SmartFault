namespace SmartFault.Web.Helpers;

// Arıza fotoğraflarının diskteki konumu. Dosyalar wwwroot dışında; erişim yetki kontrolüyle.
public static class FaultPhotoStorage
{
    private const string StorageFolderName = "storage";
    private const string FaultsFolderName = "faults";

    // Kabul edilen uzantılar ve Content-Type değerleri.
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
    };

    // Arızaya ait fotoğrafların klasör yolunu oluşturur.
    public static string FolderFor(string contentRootPath, string faultId)
        => Path.Combine(contentRootPath, StorageFolderName, FaultsFolderName, SafeSegment(faultId));

    // Url'den yalnızca dosya adını alarak fiziksel yolu oluşturur — böylece
    // path traversal gibi klasör dışına çıkma riski engellenir.
    public static string? PhysicalPathFor(string contentRootPath, string faultId, string url)
    {
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(faultId))
        {
            return null;
        }

        var fileName = Path.GetFileName(url);
        if (string.IsNullOrWhiteSpace(fileName) || !ContentTypes.ContainsKey(Path.GetExtension(fileName)))
        {
            return null;
        }

        return Path.Combine(FolderFor(contentRootPath, faultId), fileName);
    }

    // Dosya uzantısına göre Content-Type döndürür.
    public static string? ContentTypeFor(string fileNameOrUrl)
        => ContentTypes.TryGetValue(Path.GetExtension(fileNameOrUrl) ?? "", out var type) ? type : null;

    // Fault.Id'yi güvenli bir klasör adına dönüştürür.
    private static string SafeSegment(string value)
    {
        var chars = value.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray();
        return chars.Length == 0 ? "_" : new string(chars);
    }
}