using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SmartFault.Api.Entities;

namespace SmartFault.Api.Services;

// JWT üretimi. Payload şifreli değil yalnızca imzalıdır, bu yüzden gizli veri konmaz.
// Claim kümesi Web'in çerezine yazdığı kümeyle aynı tutulur.
public class TokenService : ITokenService
{
    private readonly IConfiguration _config;

    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    public (string Token, DateTime ExpiresAt) CreateToken(AppUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("SecurityStamp", user.SecurityStamp)
        };

        if (user.EmployeeId is int employeeId)
        {
            claims.Add(new Claim("EmployeeId", employeeId.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Çerez ömrüyle aynı: 8 saat.
        var hours = _config.GetValue<int?>("Jwt:ExpiryHours") ?? 8;
        var expiresAt = DateTime.UtcNow.AddHours(hours);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
