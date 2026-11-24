namespace SmartFault.Web.Services.Api;

// POST /api/outages ve PUT /api/outages/{id} başarı yanıtı.
public class OutageWriteResponse
{
    public string Id { get; set; } = "";
    public string Area { get; set; } = "";
}
