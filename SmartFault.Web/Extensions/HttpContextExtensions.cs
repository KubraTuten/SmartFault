namespace SmartFault.Web.Extensions;

//İstemci IP adresini okumanın tek yeri — audit log kayıtları için kullanılıyor 


public static class HttpContextExtensions
{
    public static string GetClientIp(this HttpContext context)
        => context.Connection.RemoteIpAddress?.ToString() ?? "";

    // CSP nonce'u: middleware her istek için üretip HttpContext.Items'a koyar.
    // Middleware çalışmadıysa boş döner ve script CSP tarafından engellenir.
    public static string GetCspNonce(this HttpContext context)
        => context.Items.TryGetValue("csp-nonce", out var value) && value is string nonce
            ? nonce
            : "";
}
