using SmartFault.Web.Helpers;

namespace SmartFault.Web.Services;

public class FaultPhotoService : IFaultPhotoService
{
    private const int MaxPhotos = 5;
    private const long MaxBytesPerPhoto = 5 * 1024 * 1024; // 5 MB

    // Uzantıya göre dosyanın gerçek formatı magic bytes ile kontrol edilir.
    private static readonly Dictionary<string, Func<byte[], bool>> SignatureChecks = new()
    {
        [".jpg"] = IsJpeg,
        [".jpeg"] = IsJpeg,
        [".png"] = IsPng,
        [".webp"] = IsWebp,
    };

    private readonly IWebHostEnvironment _env;
    private readonly ILogger<FaultPhotoService> _logger;

    public FaultPhotoService(IWebHostEnvironment env, ILogger<FaultPhotoService> logger)
    {
        _env = env;
        _logger = logger;
    }

    public async Task<FaultPhotoSaveResult> SaveAsync(string faultId, IReadOnlyList<IFormFile>? photos)
    {
        var noRejections = Array.Empty<string>();

        if (photos == null || photos.Count == 0)
        {
            return new FaultPhotoSaveResult(new List<string>(), noRejections);
        }

        var rejected = new List<string>();

        if (photos.Count > MaxPhotos)
        {
            rejected.Add($"En fazla {MaxPhotos} fotoğraf ekleyebilirsiniz.");
        }

        // 1. AŞAMA — doğrulama. Tüm dosyalar bellekte okunur ve kontrol edilir.
        // Bir dosya bile geçersizse hiçbiri diske yazılmaz.
        var validated = new List<(string Extension, byte[] Bytes)>();

        foreach (var file in photos.Take(MaxPhotos))
        {
            if (file.Length == 0 || file.Length > MaxBytesPerPhoto)
            {
                _logger.LogInformation(
                    "Photo rejected for fault {FaultId}: size {Size} bytes outside allowed range.",
                    faultId, file.Length);
                rejected.Add($"“{file.FileName}” boş ya da 5 MB'tan büyük.");
                continue;
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!SignatureChecks.TryGetValue(ext, out var checkSignature))
            {
                _logger.LogInformation(
                    "Photo rejected for fault {FaultId}: extension {Extension} is not allowed.",
                    faultId, ext);
                rejected.Add($"“{file.FileName}” desteklenen bir görsel değil; yalnızca JPG, PNG veya WEBP kabul edilir.");
                continue;
            }

            using var buffer = new MemoryStream();
            await using (var source = file.OpenReadStream())
            {
                await source.CopyToAsync(buffer);
            }

            var bytes = buffer.ToArray();
            if (!checkSignature(bytes))
            {
                // Uzantı ile gerçek dosya içeriği eşleşmiyorsa dosya reddedilir.
                _logger.LogWarning(
                    "Photo rejected for fault {FaultId}: content does not match declared type {Extension}.",
                    faultId, ext);
                rejected.Add($"“{file.FileName}” geçerli bir görsel dosyası değil.");
                continue;
            }

            validated.Add((ext, bytes));
        }

        // Herhangi bir dosya reddedildiyse kullanıcıya gerekçeleri bildirilir; hiçbir şey yazılmaz.
        if (rejected.Count > 0)
        {
            _logger.LogWarning("{Rejected} of {Total} uploaded photo(s) rejected for fault {FaultId}; nothing saved.",
                rejected.Count, photos.Count, faultId);
            return new FaultPhotoSaveResult(new List<string>(), rejected);
        }

        // 2. AŞAMA — kalıcılaştırma. Tüm dosyalar geçerli; diske yazılır.
        var savedUrls = new List<string>();

        foreach (var (ext, bytes) in validated)
        {
            try
            {
                // Fotoğraflar wwwroot dışında tutulur ve yetkili controller üzerinden servis edilir.
                var folder = FaultPhotoStorage.FolderFor(_env.ContentRootPath, faultId);
                Directory.CreateDirectory(folder);

                // Dosya adı sunucu tarafında üretilir; istemciden gelen ad kullanılmaz.
                var fileName = Guid.NewGuid().ToString("N") + ext;
                var fullPath = Path.Combine(folder, fileName);
                await File.WriteAllBytesAsync(fullPath, bytes);

                // Url formatı mevcut kayıtlarla uyumlu tutulur; fotoğraf controller üzerinden açılır.
                savedUrls.Add($"/uploads/faults/{faultId}/{fileName}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex,
                    "Failed to save photo for fault {FaultId} to disk. ContentRootPath={ContentRootPath}",
                    faultId, _env.ContentRootPath);
            }
        }

        return new FaultPhotoSaveResult(savedUrls, noRejections);
    }

    // Arızanın bütün fotoğraf klasörü; API kaydı oluşmadığında sahipsiz kalmasın diye.
    public Task DeleteFolderAsync(string faultId)
    {
        var folder = FaultPhotoStorage.FolderFor(_env.ContentRootPath, faultId);
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Failed to delete photo folder for fault {FaultId}.", faultId);
        }

        return Task.CompletedTask;
    }

    // Yalnızca verilen adreslerin dosyaları; klasördeki diğer fotoğraflara dokunulmaz.
    public Task DeleteFilesAsync(string faultId, IEnumerable<string> urls)
    {
        foreach (var url in urls)
        {
            var path = FaultPhotoStorage.PhysicalPathFor(_env.ContentRootPath, faultId, url);
            if (path is null)
            {
                continue;
            }

            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Failed to delete photo {Url} for fault {FaultId}.", url, faultId);
            }
        }

        return Task.CompletedTask;
    }

    private static bool IsJpeg(byte[] h) => h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;

    private static bool IsPng(byte[] h) => h.Length >= 8
        && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
        && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A;

    private static bool IsWebp(byte[] h) => h.Length >= 12
        && h[0] == (byte)'R' && h[1] == (byte)'I' && h[2] == (byte)'F' && h[3] == (byte)'F'
        && h[8] == (byte)'W' && h[9] == (byte)'E' && h[10] == (byte)'B' && h[11] == (byte)'P';
}
