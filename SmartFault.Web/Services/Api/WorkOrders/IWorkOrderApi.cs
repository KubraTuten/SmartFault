namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki iş emri uçlarına erişim.
public interface IWorkOrderApi
{
    // Operations'ın iş emri kayıt defteri — liste + seçili detay + notlar +
    // personel listesi tek gövdede. null => API'ye ulaşılamadı.
    Task<WorkOrdersIndexApiModel?> GetAllAsync(string token, string? selectedId, int page, CancellationToken ct = default);

    // Yeni iş emri formu için uygun arızalar + personel listesi. null => API'ye ulaşılamadı.
    Task<NewWorkOrderFormDataApiModel?> GetNewOrderDataAsync(string token, CancellationToken ct = default);

    // Yeni iş emri oluşturur.
    Task<WorkOrderWriteResult> CreateAsync(string token, CreateWorkOrderRequest request, CancellationToken ct = default);

    // İş emrini bir sonraki duruma ilerletir.
    Task<WorkOrderActionResult> AdvanceStatusAsync(string token, string id, CancellationToken ct = default);

    // İş emrini iptal eder.
    Task<WorkOrderActionResult> CancelOrderAsync(string token, string id, CancellationToken ct = default);

    // İş emrinin durumunu bağlı arızaya senkronize eder.
    Task<WorkOrderActionResult> SyncFaultStatusAsync(string token, string id, CancellationToken ct = default);

    // İş emrinin sahibini başka bir ekibe devreder.
    Task<WorkOrderActionResult> TransferTeamAsync(string token, string id, TransferTeamRequest request, CancellationToken ct = default);

    // İş emrine destek ekip ekler.
    Task<WorkOrderActionResult> AddSupportingTeamAsync(string token, string id, AddSupportingTeamRequest request, CancellationToken ct = default);

    // Bir destek atamasını kapatır.
    Task<WorkOrderActionResult> RemoveSupportingTeamAsync(string token, string id, int assignmentId, CancellationToken ct = default);

    // İş emrine bir günlük notu ekler.
    Task<WorkOrderActionResult> AddNoteAsync(string token, string id, string? note, CancellationToken ct = default);

    // Kullanılan malzemeleri kaydeder (virgülle ayrılmış metin).
    Task<WorkOrderActionResult> LogMaterialsAsync(string token, string id, string? materials, CancellationToken ct = default);

    // Dashboard'ın aktif iş emirleri tablosu: tamamlanmamış işler, terminine göre sıralı.
    Task<List<ActiveWorkOrderItemApiModel>?> GetActiveAsync(string token, int take = 5, CancellationToken ct = default);
}
