namespace SmartFault.Api.Dtos;

// Arama sonucundaki arıza satırı; FaultSummary reuse edilmedi, o çok daha ağır bir şekil.
public class SearchFaultResult
{
    public string Id { get; set; } = "";
    public string? CategoryName { get; set; }
    public string Address { get; set; } = "";
}

// Arama sonucundaki personel satırı; EmployeeListItem'ın satır başına ek sorgusundan kaçınılır.
public class SearchEmployeeResult
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string? Team { get; set; }
    public string Status { get; set; } = "";
}

// Arama yanıtı; WorkOrderListItem ve TeamSummary aynen yeniden kullanıldı.
public class SearchResults
{
    public List<SearchFaultResult> Faults { get; set; } = new();
    public List<WorkOrderListItem> WorkOrders { get; set; } = new();
    public List<SearchEmployeeResult> Employees { get; set; } = new();
    public List<TeamSummary> Teams { get; set; } = new();
}
