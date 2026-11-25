using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki Field'a özel iş emri uçlarına erişim.
public interface IFieldWorkOrderApi
{
    // Oturum açan Field kullanıcısının ekibine ait açık+tamamlanan tüm görevler.
    Task<FieldWorkOrdersIndexResult> GetAllAsync(string token, CancellationToken ct = default);

    // Tamamlanan görevler, sayfalı.
    Task<PagedFieldWorkOrdersResult> GetCompletedAsync(string token, int page, CancellationToken ct = default);

    // Tek bir görevin tam detayı: iş emri + bağlı arıza + rol + günlük notları.
    Task<FieldTaskDetailResult> GetDetailsAsync(string token, string id, CancellationToken ct = default);

    // Görevi kabul eder.
    Task<WorkOrderActionResult> AcceptAsync(string token, string id, CancellationToken ct = default);

    // Görevi reddeder — sebep ve açıklama zorunludur.
    Task<WorkOrderActionResult> RejectAsync(string token, string id, WorkOrderRejectionReason reason, string? note, CancellationToken ct = default);

    // Görevi beklemeye alır.
    Task<WorkOrderActionResult> HoldAsync(string token, string id, WorkOrderHoldReason reason, string? note, CancellationToken ct = default);

    // Beklemedeki görevi kaldığı yerden devam ettirir.
    Task<WorkOrderActionResult> ResumeAsync(string token, string id, CancellationToken ct = default);

    // Görevi bir sonraki duruma ilerletir.
    Task<WorkOrderActionResult> AdvanceStatusAsync(string token, string id, CancellationToken ct = default);

    // Göreve tek bir malzeme ekler. Destek ekip de erişebilir.
    Task<WorkOrderActionResult> AddMaterialAsync(string token, string id, string? material, CancellationToken ct = default);

    // Göreve bir günlük notu ekler. Destek ekip de erişebilir.
    Task<WorkOrderActionResult> SaveNoteAsync(string token, string id, string? note, CancellationToken ct = default);

    // Web'de kaydedilmiş saha fotoğraflarının adreslerini işin arızasına ekler. Destek ekip de erişebilir.
    Task<WorkOrderActionResult> AddPhotosAsync(string token, string id, IReadOnlyList<string> photoUrls, CancellationToken ct = default);
}
