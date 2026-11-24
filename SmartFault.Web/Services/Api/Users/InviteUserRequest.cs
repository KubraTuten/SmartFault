using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// POST /api/users/invite isteği.
public class InviteUserRequest
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Role Role { get; set; }

    public int? EmployeeId { get; set; }
}
