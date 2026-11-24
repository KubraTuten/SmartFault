namespace SmartFault.Web.Services.Api;

// Id bilerek çağıran tarafından üretilir: fotoğraflar diske Fault.Id'ye göre kaydedilir,
// bu ID DB satırından önce var olmalı.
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
