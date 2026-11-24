using SmartFault.Web.Models;

namespace SmartFault.Web.Services.Api;

// Partial'ların @model tipi değişmedi; FaultApiModel bu partial'ları beslemek için
// geçici bir Fault/AiAnalysis örneğine çevrilir.
public static class FaultApiModelExtensions
{
    public static Fault ToDisplayFault(this FaultApiModel f) => new()
    {
        Id = f.Id,
        Address = f.Address,
        Latitude = f.Latitude,
        Longitude = f.Longitude,
        Priority = f.Priority,
        Category = f.CategoryName is null ? null : new FaultCategory { Name = f.CategoryName },
        Ai = f.Ai?.ToDisplayAiAnalysis()
    };

    public static AiAnalysis ToDisplayAiAnalysis(this AiAnalysisApiModel ai) => new()
    {
        PredictedCategory = ai.PredictedCategory,
        Confidence = ai.Confidence,
        SuggestedPriority = ai.SuggestedPriority,
        Accepted = ai.Accepted,
        Alternatives = ai.Alternatives.Select(a => new AiAlternative(a.Label, a.Percent)).ToList()
    };
}
