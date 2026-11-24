namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki denetim kaydı (audit log) uç noktalarına erişim.
// Salt okunur — hiçbir yazma action'ı yok.
public interface ILogsApi
{
    Task<PagedLogsApiModel?> GetAllAsync(
        string token, string? module, bool? success, string? q, int page, CancellationToken ct = default);

    // CSV dışa aktarma için: sayfalama yok, aynı filtrelerle eşleşen tüm kayıtlar.
    Task<List<LogEntrySummaryApiModel>?> GetExportAsync(
        string token, string? module, bool? success, string? q, CancellationToken ct = default);

    // CSV export'un kendi denetim kaydı; başarısız olsa da indirme engellenmez.
    Task LogExportAuditAsync(string token, int rowCount, string clientIp, CancellationToken ct = default);
}
