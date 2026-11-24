using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// GET /api/employees yanıtındaki tek bir liste satırı — Status metin olarak
// gelir ("OnTask" gibi), Web enum'una çevrilir.
public class EmployeeListItemApiModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Team { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string Phone { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EmployeeStatus Status { get; set; }

    public int ActiveOrders { get; set; }
    public int CompletedOrders { get; set; }

    // Bu personele bağlı bir login hesabı varsa e-postası; yoksa null.
    public string? Email { get; set; }
    public bool HasLogin => !string.IsNullOrEmpty(Email);
}

// GET /api/employees sayfalı yanıtı.
public class PagedEmployeesApiModel
{
    public List<EmployeeListItemApiModel> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public int TeamCount { get; set; }
    public int OnTaskCount { get; set; }
    public int AvailableCount { get; set; }
    public int OfflineCount { get; set; }
    public int ActiveOrdersSum { get; set; }
}

// GET /api/employees/unlinked yanıtındaki tek bir kayıt.
public class UnlinkedEmployeeApiModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Team { get; set; } = "";
}

// POST /api/employees ve PUT /api/employees/{id} başarı yanıtı.
public class EmployeeWriteResponseApiModel
{
    public int Id { get; set; }
}
