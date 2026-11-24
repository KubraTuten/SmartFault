namespace SmartFault.Web.Services.Api;

// GET /api/outages/operations yanıtının tamamı.
public class PagedOutagesApiModel
{
    public List<OutageDetailApiModel> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
}
