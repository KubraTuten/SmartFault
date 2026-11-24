namespace SmartFault.Api.Dtos;

// Web'in dosyayı kendi diskinden servis edebilmesi için gereken minimum bilgi.
public class FaultPhotoAccess
{
    public string FaultId { get; set; } = "";
    public string Url { get; set; } = "";
}
