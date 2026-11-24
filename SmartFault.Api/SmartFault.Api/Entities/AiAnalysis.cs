using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// Fault üzerinde OwnsOne ile gömülü (ayrı tablo değil). Bu alanı üreten kod yok,
// yalnızca AcceptAi var olan bir değeri kabul ediyor — canlı veride hep boş.
public class AiAnalysis
{
    public string PredictedCategory { get; set; } = "";
    public int Confidence { get; set; }
    public Priority SuggestedPriority { get; set; }
    public List<AiAlternative> Alternatives { get; set; } = new();
    public bool Accepted { get; set; }
}

// Ai üzerinde "OwnsMany".
public class AiAlternative
{
    public string Label { get; set; } = "";
    public int Percent { get; set; }
}
