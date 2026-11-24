using SmartFault.Web.Models.Enums;
namespace SmartFault.Web.Models;

public class AiAnalysis
{
    public string PredictedCategory { get; set; } = "";
    public int Confidence { get; set; }             // 0-100
    public Priority SuggestedPriority { get; set; }
    public List<AiAlternative> Alternatives { get; set; } = new();
    public bool Accepted { get; set; }
}
