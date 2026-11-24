using System.Text.Json.Serialization;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Dtos;

// PUT /api/users/{id} — yalnızca ad/e-posta/rol günceller; oluşturma ve parola işlemleri ayrı uçlarda.
public class EditUserRequest
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Role Role { get; set; }
}
