namespace SmartFault.Api.Entities;

// Bir arızaya ait fotoğraf kaydı. Dosya baytları API'ye taşınmaz — Url
// yalnızca bir kayıt, fiziksel dosya Web üzerinden servis edilir.
public class FaultPhoto
{
    public int Id { get; set; }
    public string FaultId { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime UploadedOn { get; set; }
}
