using System.Net;

namespace SmartFault.Api.Helpers;

// Denetim kaydı ve rate limiting için istemci IP'si.
// X-Client-Ip yalnızca aynı makinedeki Web'den (loopback) gelirse güvenilir; dışarıdan gelen başlık yok sayılır.
public static class ClientIpResolver
{
    public const string HeaderName = "X-Client-Ip";

    public static string Resolve(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote is null)
        {
            return "";
        }

        if (remote.IsIPv4MappedToIPv6)
        {
            remote = remote.MapToIPv4();
        }

        var fromLoopback = remote.Equals(IPAddress.Loopback) || remote.Equals(IPAddress.IPv6Loopback);

        if (fromLoopback
            && context.Request.Headers.TryGetValue(HeaderName, out var header)
            && IPAddress.TryParse(header[0], out var forwarded))
        {
            return forwarded.ToString();
        }

        return remote.ToString();
    }
}
