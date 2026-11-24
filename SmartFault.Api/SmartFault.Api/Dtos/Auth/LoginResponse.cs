namespace SmartFault.Api.Dtos;

// Başarılı giriş yanıtı.
public class LoginResponse
{
    public string Token { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public AuthenticatedUser User { get; set; } = new();
}

// Giriş yapan kullanıcının dışarıya verilebilir alanları; PasswordHash/SecurityStamp yok.
public class AuthenticatedUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public int? EmployeeId { get; set; }
}
