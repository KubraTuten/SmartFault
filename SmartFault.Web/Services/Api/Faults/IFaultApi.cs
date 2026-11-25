using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki arıza uçlarına erişim.
public interface IFaultApi
{
    // Oturum açan Customer'ın kendi arızaları. null => API'ye ulaşılamadı.
    Task<List<FaultApiModel>?> GetAllAsync(string token, CancellationToken ct = default);

    // Operations'ın arıza kayıt defteri — filtre/sayfalama. null => API'ye ulaşılamadı.
    Task<PagedFaultsApiModel?> GetForOperationsAsync(
        string token, string? category, Priority? priority, FaultStatus? status, int page, CancellationToken ct = default);

    // Tek bir arıza (Customer/Operations ortak; sahiplik kontrolü API'de).
    Task<FaultLookupResult> GetByIdAsync(string token, string id, CancellationToken ct = default);

    // Guest'in arıza takibi — kimliğe değil telefona dayalı.
    Task<FaultLookupResult> TrackAsync(string faultId, IReadOnlyList<string> candidates, string clientIp, CancellationToken ct = default);

    // Customer'ın kendi arızasını bildirmesi.
    Task<FaultWriteResult> CreateAsync(string token, CreateFaultRequest request, CancellationToken ct = default);

    // Misafirin arıza bildirmesi — kimlik doğrulama yok.
    Task<FaultWriteResult> CreateGuestAsync(CreateFaultRequest request, string clientIp, CancellationToken ct = default);

    // Operations'ın arızayı düzenlemesi. Geocoding kararı Web'de verilir — bu
    // metot yalnızca çözülmüş son değerleri gönderir.
    Task<FaultWriteResult> EditAsync(string token, string id, EditFaultRequest request, CancellationToken ct = default);

    // Arızayı giderildi olarak işaretler.
    Task<FaultWriteResult> ResolveAsync(string token, string id, CancellationToken ct = default);

    // Yapay zeka önerisini kabul eder.
    Task<FaultWriteResult> AcceptAiAsync(string token, string id, CancellationToken ct = default);

    // Customer'ın çözülmüş bir arızayı değerlendirmesi.
    Task<FaultWriteResult> SubmitRatingAsync(string token, string id, SubmitRatingRequest request, CancellationToken ct = default);

    // Arızaya ekip atar — açık bir iş emri varsa devir mantığından geçer.
    // Mesaj metni API'den (WorkOrderActionResult ile aynı desen).
    Task<WorkOrderActionResult> AssignTeamAsync(string token, string id, int teamId, CancellationToken ct = default);

    // Bir fotoğrafı görüntüleyebilir misin? FaultPhotosController için. null =>
    // bulunamadı veya yetkisiz (ikisi ayırt edilmez) veya API'ye ulaşılamadı.
    Task<FaultPhotoAccessApiModel?> GetPhotoAccessAsync(string token, int photoId, CancellationToken ct = default);

    // Operations Dashboard'ın haritası + /Home/Map — sayfalanmamış, filtre
    // destekli. status verilmezse Resolved hariç tutulur. null => API'ye ulaşılamadı.
    Task<List<FaultApiModel>?> GetForMapAsync(
        string token, string? category, Priority? priority, FaultStatus? status, CancellationToken ct = default);
}
