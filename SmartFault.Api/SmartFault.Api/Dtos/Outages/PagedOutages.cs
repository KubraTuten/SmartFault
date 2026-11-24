namespace SmartFault.Api.Dtos;

// GET /api/outages/operations yanıtının tamamı — liste ve sayfalama bilgisini birlikte taşır.
public class PagedOutages
{
    public List<OutageDetail> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
}
