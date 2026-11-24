using System.ComponentModel.DataAnnotations;

namespace SmartFault.Api.Dtos;

// Giriş isteği gövdesi.
public class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";

    // Hangi portaldan giriş yapıldığı: bir Customer hesabı Operations ekranından giremez.
    [Required]
    public string Portal { get; set; } = "";
}
