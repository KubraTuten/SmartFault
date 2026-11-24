namespace SmartFault.Api.Dtos;

// Ortak başarı yanıtı; mesaj metnini API üretir, Web olduğu gibi gösterir.
public class WorkOrderActionResponse
{
    public string Id { get; set; } = "";
    public string Message { get; set; } = "";
}
