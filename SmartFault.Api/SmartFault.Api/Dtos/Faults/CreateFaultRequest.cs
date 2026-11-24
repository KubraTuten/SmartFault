namespace SmartFault.Api.Dtos;

// POST /api/faults ve /guest ortak gövdesi. String alanlar nullable, doğrulama elle yapılır.
// Id istemciden gelir: Web fotoğrafları diske bu ID ile kaydeder.
public class CreateFaultRequest
{
    public string Id { get; set; } = "";
    public string? Category { get; set; }
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? ReporterName { get; set; }
    public string? ReporterPhone { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public List<string> PhotoUrls { get; set; } = new();
}
