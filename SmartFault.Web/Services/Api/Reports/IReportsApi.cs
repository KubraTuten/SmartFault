namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki rapor/istatistik uçlarına erişim — Operations
// Dashboard ve Reports sayfasının tüm istatistik ihtiyacı burada.
public interface IReportsApi
{
    // Arıza sayaçları. since: yalnızca o tarihten sonra bildirilenler (Raporlar
    // tarih aralığı). null = tümü. null dönüş => API'ye ulaşılamadı.
    Task<FaultSummaryApiModel?> GetSummaryAsync(string token, DateTime? since = null, CancellationToken ct = default);

    // Son `days` gündeki günlük Reported/Resolved sayıları.
    Task<FaultTrendApiModel?> GetTrendByDayAsync(string token, int days, CancellationToken ct = default);

    // Son `months` aydaki aylık Reported/Resolved sayıları.
    Task<FaultTrendApiModel?> GetTrendByMonthAsync(string token, int months, CancellationToken ct = default);

    // Kategoriye göre arıza sayıları.
    Task<FaultCountsApiModel?> GetCountsByCategoryAsync(string token, DateTime? since = null, CancellationToken ct = default);

    // Önceliğe göre arıza sayıları.
    Task<FaultCountsApiModel?> GetCountsByPriorityAsync(string token, DateTime? since = null, CancellationToken ct = default);

    // Her ekip için tamamlanan/aktif iş emri sayıları + müşteri puanı.
    Task<List<TeamPerformanceApiModel>?> GetTeamPerformanceAsync(string token, CancellationToken ct = default);

    // Reports/ExportCsv'nin kendi denetim kaydı. Başarısız olursa hata loglanır
    // ama CSV indirmesi engellenmez — ILogsApi.LogExportAuditAsync ile aynı gerekçe.
    Task LogReportsExportAuditAsync(string token, string rangeLabel, string clientIp, CancellationToken ct = default);

    // Operations Home/ExportCsv'nin (kontrol paneli özeti) kendi denetim kaydı.
    Task LogDashboardExportAuditAsync(string token, string clientIp, CancellationToken ct = default);
}
