using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Operations;

// Üst bar arama sonuçları; AppUser dahil değil, hesap bilgileri Users & Roles'te yönetilir.
public class SearchResultsVm
{
    public string Query { get; set; } = "";

    public List<SearchFaultResultApiModel> Faults { get; set; } = new();
    public List<WorkOrderListItemApiModel> WorkOrders { get; set; } = new();
    public List<SearchEmployeeResultApiModel> Employees { get; set; } = new();
    public List<TeamApiModel> Teams { get; set; } = new();

    public int TotalCount => Faults.Count + WorkOrders.Count + Employees.Count + Teams.Count;

    public bool HasResults => TotalCount > 0;
}
