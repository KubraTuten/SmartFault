using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki planlı kesinti uç noktalarına erişim.
public interface IOutageApi
{
    // Tüm kesintiler, filtresiz. null = API'ye ulaşılamadı; boş liste = gerçekten kesinti yok —
    // ikisi karışırsa müşteriye yanlış "güvendesiniz" izlenimi verirdik.
    Task<IReadOnlyList<OutageApiModel>?> GetAllAsync(CancellationToken ct = default);

    // Operations kesinti listesi: arama/durum/sayfalama + InternalNote. Bearer token parametre olarak geçirilir.
    Task<PagedOutagesApiModel?> GetForOperationsAsync(
        string token, string? q, OutageStatus? status, int page, CancellationToken ct = default);

    // Yeni planlı kesinti oluşturur. Id sunucu tarafında üretilir.
    Task<OutageWriteResult> CreateAsync(
        string token, string area, DateTime startsOn, DateTime endsOn,
        string publicDescription, string? internalNote, CancellationToken ct = default);

    // Mevcut bir planlı kesintiyi günceller. İptal bu metottan yapılmaz.
    Task<OutageWriteResult> EditAsync(
        string token, string id, string area, DateTime startsOn, DateTime endsOn,
        string publicDescription, string? internalNote, OutageStatus status, CancellationToken ct = default);

    // Kesintiyi iptal eder — kayıt korunur, açık atamalar kapatılır.
    Task<OutageWriteResult> CancelAsync(string token, string id, string reason, CancellationToken ct = default);

    // Kesintiyi kalıcı olarak siler. Yalnızca hatalı kayıt düzeltmesi içindir.
    Task<OutageWriteResult> DeleteAsync(string token, string id, CancellationToken ct = default);

    // Kesintiye bir ekip atar.
    Task<AssignmentActionResult> AssignTeamAsync(string token, string outageId, int teamId, CancellationToken ct = default);

    // Bir ekip atamasını kapatır.
    Task<AssignmentActionResult> EndAssignmentAsync(string token, int assignmentId, CancellationToken ct = default);

    // Oturum açan Field kullanıcısının ekibine ait tüm atamalar (açık+kapalı).
    // null => API'ye ulaşılamadı veya beklenmeyen bir durum koduyla döndü.
    Task<FieldAssignmentsApiModel?> GetForFieldAsync(string token, CancellationToken ct = default);

    // Field kullanıcısının kendi ekibinin görevini tamamlandı işaretlemesi.
    Task<AssignmentActionResult> CompleteAssignmentAsync(string token, int assignmentId, string? note, CancellationToken ct = default);
}
