namespace SmartFault.Api.Dtos;

// GET /api/outages/field satırı: yalnızca çağıranın kendi ekibinin ataması, düz bir satırda.
public class FieldAssignmentSummary
{
    public string OutageId { get; set; } = "";
    public string Area { get; set; } = "";
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string PublicDescription { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime? CancelledOn { get; set; }

    public int AssignmentId { get; set; }
    public string Team { get; set; } = "";
    public DateTime AssignedOn { get; set; }
    public DateTime? EndedOn { get; set; }
    public string? EndNote { get; set; }
}

// GetForField dış zarfı; atama listesi boş olsa da ekip adı görünsün diye TeamName ayrı.
public class FieldAssignmentsResponse
{
    public string TeamName { get; set; } = "";
    public List<FieldAssignmentSummary> Assignments { get; set; } = new();
}
