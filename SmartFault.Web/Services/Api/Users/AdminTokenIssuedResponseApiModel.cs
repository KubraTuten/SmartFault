namespace SmartFault.Web.Services.Api;

// POST /api/users/invite, /{id}/resend-invitation, /{id}/send-password-reset
// başarılı yanıtlarının gövdesi.
public class AdminTokenIssuedResponseApiModel
{
    public string Token { get; set; } = "";
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public string Purpose { get; set; } = "";
}
