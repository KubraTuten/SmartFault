using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Models;

// Bir arızaya ait fotoğraf kaydı.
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
