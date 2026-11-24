using SmartFault.Web.Models.Enums;
namespace SmartFault.Web.Models;

public class AppUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";

    // Her kullanıcı için telefon zorunlu.
    public string Phone { get; set; } = "";

    public Role Role { get; set; }
    public bool Active { get; set; } = true;

    // Hiç giriş yapmadıysa null.
    public DateTime? LastActive { get; set; }

    // Field kullanıcısının bağlı olduğu Employee kaydı.
    public int? EmployeeId { get; set; }

    // Hesap bazlı başarısız giriş ve kilitleme bilgileri.
    public int FailedLoginCount { get; set; }

    // null = kilitli değil; süre dolunca hesap otomatik açılır.
    public DateTime? LockoutEndsOn { get; set; }

    // Aktivasyon tamamlanınca dolar — kullanıcı yalnızca o adrese gelen e-postayla parola
    // belirleyebildiği için bu, adresin sahiplik kanıtıdır. Self-servis kayıtta şimdilik null.
    public DateTime? EmailConfirmedOn { get; set; }

    // Parola her değiştiğinde yenilenir ve çerezdeki claim'le periyodik karşılaştırılır;
    // uyuşmazsa oturum düşürülür — böylece başka açık oturumlar (çalınmış çerez) geçersiz kalır.
    public string SecurityStamp { get; set; } = "";
}