namespace SmartFault.Api.Dtos;

// GET /api/outages kaydı. InternalNote gibi Operations'a özel alanlar bilerek yok.
public class OutageSummary
{
    public string Id { get; set; } = "";
    public string Area { get; set; } = "";
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string PublicDescription { get; set; } = "";
    public string Status { get; set; } = "";
}
