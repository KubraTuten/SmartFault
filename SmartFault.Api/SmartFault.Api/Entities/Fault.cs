using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// Arıza. AssignedTeam bilerek string: görevlendirme anındaki ekip adının kaydı,
// Employee.Team sonradan değişse de bu değişmemeli.
public class Fault
{
    public string Id { get; set; } = "";
    public DateTime ReportedOn { get; set; }

    public int? CategoryId { get; set; }
    public FaultCategory? Category { get; set; }

    public string Description { get; set; } = "";
    public string Address { get; set; } = "";
    public int? UserId { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public Priority Priority { get; set; }
    public FaultStatus Status { get; set; }

    public string AssignedTeam { get; set; } = "Unassigned";

    public string ReporterName { get; set; } = "";
    public string ReporterPhone { get; set; } = "";

    public List<FaultPhoto> Photos { get; set; } = new();

    public AiAnalysis? Ai { get; set; }
    public int? Rating { get; set; }
    public string? RatingComment { get; set; }
}
