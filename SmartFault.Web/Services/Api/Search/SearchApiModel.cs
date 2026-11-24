using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// GET /api/search yanıtındaki Fault satırı.
public class SearchFaultResultApiModel
{
    public string Id { get; set; } = "";
    public string? CategoryName { get; set; }
    public string Address { get; set; } = "";
}

// GET /api/search yanıtındaki Employee satırı — Status metin olarak gelir,
// Web enum'una çevrilir.
public class SearchEmployeeResultApiModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string? Team { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EmployeeStatus Status { get; set; }
}

// GET /api/search yanıtının tamamı. WorkOrders için WorkOrderListItemApiModel,
// Teams için TeamApiModel aynen reuse edildi.
public class SearchResultsApiModel
{
    public List<SearchFaultResultApiModel> Faults { get; set; } = new();
    public List<WorkOrderListItemApiModel> WorkOrders { get; set; } = new();
    public List<SearchEmployeeResultApiModel> Employees { get; set; } = new();
    public List<TeamApiModel> Teams { get; set; } = new();
}
