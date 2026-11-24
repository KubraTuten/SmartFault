using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// PUT /api/users/{id} isteği.
public class EditUserRequest
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Role Role { get; set; }
}
