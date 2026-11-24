namespace SmartFault.Api.Services;

// Logs tablosuna kayıt ekleyen tek yazma noktası. Anonim işlemlerde userId
// null olabilir.
public interface IAuditService
{
    Task LogAsync(int? userId, string action, string module, string ipAddress, bool success = true);
}
