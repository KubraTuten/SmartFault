using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Models;

// Hesap aktivasyonu ve parola sıfırlamanın ortak, tek kullanımlık ve süreli token kaydı.
// Ham token saklanmaz, yalnızca SHA-256 özeti tutulur; süresi geçen veya tüketilen kabul edilmez.
public class AccountToken
{
    public int Id { get; set; }

    // Token'ın ait olduğu kullanıcı; kullanıcı silinirse token'ları da silinir.
    public int UserId { get; set; }
    public AppUser? User { get; set; }

    // Ham token'ın SHA-256 özeti (büyük harf hex, 64 karakter). Ham token saklanmaz.
    public string TokenHash { get; set; } = "";

    public AccountTokenPurpose Purpose { get; set; }

    public DateTime CreatedOn { get; set; }
    public DateTime ExpiresOn { get; set; }

    // null = henüz kullanılmadı. Dolu = tüketildi veya iptal edildi.
    public DateTime? ConsumedOn { get; set; }
}
