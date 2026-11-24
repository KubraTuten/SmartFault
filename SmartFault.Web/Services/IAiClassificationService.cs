using SmartFault.Web.Models;

namespace SmartFault.Web.Services;

// Fotoğrafa göre kategori/öncelik önerir; karar Operations'ta, AI yalnızca öneri verir.
public interface IAiClassificationService
{
    Task<AiAnalysis> AnalyzeAsync(string faultId, Stream image, CancellationToken ct = default);
}
