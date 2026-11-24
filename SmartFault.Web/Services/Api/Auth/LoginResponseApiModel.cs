namespace SmartFault.Web.Services.Api;

// API'nin login yanıtı. User alanı yok: SecurityStamp taşımadığı için kimlik
// bunun yerine Token'ın claim'lerinden kurulur.
public class LoginResponseApiModel
{
    public string Token { get; set; } = "";
}
