using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// PUT /api/employees/{id} isteği.
public class EditEmployeeRequest
{
    public string Name { get; set; } = "";
    public string Team { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string Phone { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EmployeeStatus Status { get; set; }
}
