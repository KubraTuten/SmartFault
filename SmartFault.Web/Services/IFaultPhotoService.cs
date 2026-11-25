namespace SmartFault.Web.Services;

// Kaydedilen URL'ler ve reddedilen dosyaların gerekçeleri; Rejected doluysa hiçbir dosya kaydedilmedi.
public record FaultPhotoSaveResult(List<string> SavedUrls, IReadOnlyList<string> Rejected);

// En fazla 5 fotoğraf doğrulanır ve kaydedilir; biri bile geçersizse hiçbiri kaydedilmez.
public interface IFaultPhotoService
{
    Task<FaultPhotoSaveResult> SaveAsync(string faultId, IReadOnlyList<IFormFile>? photos);

    // API kaydı başarısız olunca diske yazılmış dosyaları temizlemek için.
    Task DeleteFolderAsync(string faultId);
    Task DeleteFilesAsync(string faultId, IEnumerable<string> urls);
}
