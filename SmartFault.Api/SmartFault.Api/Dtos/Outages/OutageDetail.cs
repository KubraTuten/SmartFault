namespace SmartFault.Api.Dtos;

// Operations kaydı; OutageSummary'den farkı InternalNote ve iptal sebebini taşıması.
public class OutageDetail
{
    public string Id { get; set; } = "";
    public string Area { get; set; } = "";
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string PublicDescription { get; set; } = "";
    public string? InternalNote { get; set; }
    public string Status { get; set; } = "";
    public DateTime? CancelledOn { get; set; }
    public string? CancellationReason { get; set; }

    public List<OutageAssignmentSummary> Assignments { get; set; } = new();
}

// Tek bir ekip ataması; Operations listesi yalnızca Team adını gösterir.
public class OutageAssignmentSummary
{
    public int Id { get; set; }
    public string Team { get; set; } = "";
    public DateTime AssignedOn { get; set; }
    public DateTime? EndedOn { get; set; }
    public string? EndNote { get; set; }
}
