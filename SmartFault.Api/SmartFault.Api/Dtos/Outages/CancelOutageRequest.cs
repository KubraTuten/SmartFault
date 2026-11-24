namespace SmartFault.Api.Dtos;

// POST /api/outages/{id}/cancel. Reason nullable — doğrulama action içinde elle yapılıyor.
public class CancelOutageRequest
{
    public string? Reason { get; set; }
}
