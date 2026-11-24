using System.Text.Json.Serialization;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Dtos;

// PUT /api/employees/{id}. Email taşımaz; Status JSON'da metin olarak gelir.
public class EditEmployeeRequest
{
    public string Name { get; set; } = "";
    public string Team { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string Phone { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EmployeeStatus Status { get; set; }
}
