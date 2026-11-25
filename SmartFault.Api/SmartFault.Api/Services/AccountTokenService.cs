using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Services;

public class AccountTokenService : IAccountTokenService
{
    private readonly SmartFaultDbContext _context;

    public AccountTokenService(SmartFaultDbContext context)
    {
        _context = context;
    }

    // Aktivasyon: yeni çalışan e-postasını hemen görmeyebilir, geniş tutuldu.
    private static readonly TimeSpan ActivationLifetime = TimeSpan.FromHours(72);

    // Parola sıfırlama: kısa pencere, riski azaltır.
    private static readonly TimeSpan PasswordResetLifetime = TimeSpan.FromHours(1);

    // Müşteri kaydı e-posta doğrulaması: yalnızca hesabı etkinleştirir, parola değiştirmez.
    public static readonly TimeSpan EmailConfirmationLifetime = TimeSpan.FromHours(24);

    // Ham token: 256 bit rastgele, URL-güvenli base64 (dolgusuz).
    private const int TokenByteLength = 32;

    public async Task<string> IssueAsync(int userId, AccountTokenPurpose purpose, CancellationToken ct = default)
    {
        // Aynı kullanıcının aynı amaçtaki önceki açık token'ları geçersiz kılınır;
        // her zaman yalnızca en son gönderilen bağlantı çalışır.
        var open = await _context.AccountTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.ConsumedOn == null)
            .ToListAsync(ct);

        var now = DateTime.Now;
        foreach (var stale in open)
        {
            stale.ConsumedOn = now;
        }

        var rawToken = GenerateRawToken();

        _context.AccountTokens.Add(new AccountToken
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = Hash(rawToken),
            CreatedOn = now,
            ExpiresOn = now.Add(purpose switch
            {
                AccountTokenPurpose.Activation => ActivationLifetime,
                AccountTokenPurpose.EmailConfirmation => EmailConfirmationLifetime,
                _ => PasswordResetLifetime
            })
        });

        await _context.SaveChangesAsync(ct);

        return rawToken;
    }

    public async Task<AccountToken?> ValidateAsync(string rawToken, AccountTokenPurpose purpose, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return null;
        }

        var hash = Hash(rawToken);

        var token = await _context.AccountTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == purpose, ct);

        if (token == null || token.ConsumedOn != null || token.ExpiresOn <= DateTime.Now)
        {
            return null;
        }

        return token;
    }

    public async Task ConsumeAsync(AccountToken token, CancellationToken ct = default)
    {
        if (token.ConsumedOn != null)
        {
            return;
        }

        token.ConsumedOn = DateTime.Now;
        await _context.SaveChangesAsync(ct);
    }

    private static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenByteLength);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static string Hash(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes); // 64 karakter büyük harf hex
    }
}
