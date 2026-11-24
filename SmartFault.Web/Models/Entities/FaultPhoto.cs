namespace SmartFault.Web.Models;

// Bir arızaya ait fotoğraf kaydı.
public class FaultPhoto
{
    public int Id { get; set; }
    public string FaultId { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime UploadedOn { get; set; }
}
