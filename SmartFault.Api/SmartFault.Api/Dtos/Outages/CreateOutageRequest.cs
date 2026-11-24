namespace SmartFault.Api.Dtos;

// POST /api/outages. Area/PublicDescription nullable: [ApiController]'ın örtük-required
// kontrolü devreye girip ValidateInput'un Türkçe mesajını engellemesin diye.
public class CreateOutageRequest
{
    public string? Area { get; set; }
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string? PublicDescription { get; set; }
    public string? InternalNote { get; set; }
}
