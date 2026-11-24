using SmartFault.Api.Entities;

namespace SmartFault.Api.Services;

public interface ITokenService
{
    // Kullanıcı için imzalı bir JWT üretir ve geçerlilik bitişini birlikte döndürür.
    (string Token, DateTime ExpiresAt) CreateToken(AppUser user);
}
