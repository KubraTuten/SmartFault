namespace SmartFault.Api.Entities;

// Kesintiye görevlendirilen saha ekibi. Navigasyon yok: liste yalnızca Team adını gösterir.
public class OutageAssignment
{
    public int Id { get; set; }

    public string OutageId { get; set; } = "";

    public string Team { get; set; } = "";

    public int? EmployeeId { get; set; }

    public DateTime AssignedOn { get; set; }

    public DateTime? EndedOn { get; set; }
    public string? EndNote { get; set; }
}
