using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// Giriş hesabı — "Users" tablosu. PasswordHash/SecurityStamp içerdiği için asla
// doğrudan JSON'a çevrilmez; yanıtlarda Dtos altındaki tipler kullanılır.
public class AppUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Phone { get; set; } = "";

    public Role Role { get; set; }
    public bool Active { get; set; } = true;

    public DateTime? LastActive { get; set; }

    // Field kullanıcısının bağlı olduğu Employee kaydı.
    public int? EmployeeId { get; set; }

    // Hesap bazlı başarısız giriş ve kilitleme.
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEndsOn { get; set; }

    public DateTime? EmailConfirmedOn { get; set; }

    // Parola her değiştiğinde yenilenir; eski oturumlar böyle düşürülür.
    public string SecurityStamp { get; set; } = "";
}
