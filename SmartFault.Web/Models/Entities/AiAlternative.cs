namespace SmartFault.Web.Models;

public class AiAlternative
{
    public string Label { get; set; } = "";
    public int Percent { get; set; }
    public AiAlternative() { }
    public AiAlternative(string label, int percent) { Label = label; Percent = percent; }
}
