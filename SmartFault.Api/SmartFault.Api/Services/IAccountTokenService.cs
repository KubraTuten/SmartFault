using SmartFault.Api.Entities;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Services;

// Hesap aktivasyonu ve parola sıfırlama akışlarının ortak token altyapısı —
// Issue/Validate/Consume tüm akışlarda ortak kullanılır.
public interface IAccountTokenService
{
    // Yeni token üretir, aynı amaçtaki eski açık token'ları iptal eder.
    // Ham token yalnızca burada, üretildiği anda mevcuttur.
    Task<string> IssueAsync(int userId, AccountTokenPurpose purpose, CancellationToken ct = default);

    // Ham token'ı doğrular ama tüketmez; salt okunur kontroller için de kullanılır.
    Task<AccountToken?> ValidateAsync(string rawToken, AccountTokenPurpose purpose, CancellationToken ct = default);

    // Token'ı tek kullanımlık olarak işaretler.
    Task ConsumeAsync(AccountToken token, CancellationToken ct = default);
}
