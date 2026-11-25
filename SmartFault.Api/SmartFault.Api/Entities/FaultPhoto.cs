using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// Bir arızaya ait fotoğraf kaydı. Dosya baytları API'ye taşınmaz — Url
// yalnızca bir kayıt, fiziksel dosya Web üzerinden servis edilir.
public class FaultPhoto
{
    public int Id { get; set; }
    public string FaultId { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime UploadedOn { get; set; }

    // Saha yüklemesinde giriş yapan kullanıcı; bildirim fotoğraflarında boş.
    public int? UploadedByUserId { get; set; }

    public PhotoSource Source { get; set; } = PhotoSource.Reporter;
}
