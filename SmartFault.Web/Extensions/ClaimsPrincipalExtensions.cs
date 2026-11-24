using System.Security.Claims;

namespace SmartFault.Web.Extensions;

// Oturum açan kullanıcının kimlik bilgilerini claim'lerden okumak için.
public static class ClaimsPrincipalExtensions
{
    // Oturum açan kullanıcının AppUser.Id'si; claim yoksa/geçersizse null.
    public static int? GetUserId(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    // Field kullanıcısının bağlı olduğu Employee.Id'si; claim yoksa/geçersizse
    // null. Bu claim yalnızca Field rolündeki kullanıcılara eklenir.
    public static int? GetEmployeeId(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirst("EmployeeId")?.Value, out var id) ? id : null;
}
