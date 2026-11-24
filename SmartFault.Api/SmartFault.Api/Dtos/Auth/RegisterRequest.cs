namespace SmartFault.Api.Dtos;

// Self-servis Customer kaydı gövdesi; asıl doğrulama Web'de, burada savunma amaçlı tekrar.
public class RegisterRequest
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Password { get; set; } = "";
}
