using System.Text.Json.Serialization;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Dtos;

// POST api/users/invite gövdesi.
public class InviteUserRequest
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Role Role { get; set; }

    public int? EmployeeId { get; set; }
}

// EmailConfigured Web'in SMTP durumudur, API bilemez. Etkin hesapta SMTP yoksa istek
// reddedilir; hiç etkinleşmemiş hesapta aktivasyon her zaman devam eder.
public class SendPasswordResetRequest
{
    public bool EmailConfigured { get; set; }
}

// Invite/ResendActivation/SendPasswordReset ortak yanıtı — ham token, Web linki kurar.
public class AdminTokenIssuedResponse
{
    public string Token { get; set; } = "";
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public string Purpose { get; set; } = "";
}
