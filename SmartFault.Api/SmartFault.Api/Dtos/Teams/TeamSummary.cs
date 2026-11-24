namespace SmartFault.Api.Dtos;

// GET /api/teams kaydı; entity ile aynı şekilde, DTO tutarlılık için var.
public class TeamSummary
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
