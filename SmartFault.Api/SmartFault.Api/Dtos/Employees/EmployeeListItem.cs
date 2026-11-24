namespace SmartFault.Api.Dtos;

// GET /api/employees liste satırı; Team adı ve varsa login e-postası düz alan olarak.
public class EmployeeListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Team { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Status { get; set; } = "";
    public int ActiveOrders { get; set; }
    public int CompletedOrders { get; set; }

    // Bu personele bağlı bir AppUser varsa e-postası; yoksa null.
    public string? Email { get; set; }
}

// GET /api/employees sayfalı yanıtı. Sayaçlar yalnızca sayfadan değil tüm personelden hesaplanır.
public class PagedEmployeesResponse
{
    public List<EmployeeListItem> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public int TeamCount { get; set; }
    public int OnTaskCount { get; set; }
    public int AvailableCount { get; set; }
    public int OfflineCount { get; set; }
    public int ActiveOrdersSum { get; set; }
}

// GET /api/employees/unlinked yanıtındaki tek bir kayıt — login hesabı olmayan
// personel, Field kullanıcı eşleştirme açılır kutusu için.
public class UnlinkedEmployee
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Team { get; set; } = "";
}
