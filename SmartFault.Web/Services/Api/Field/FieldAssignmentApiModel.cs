using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Bir kesinti + benim ekibimin tek ataması, düz; başka ekiplerin atamasını taşımaz.
public class FieldAssignmentApiModel
{
    public string OutageId { get; set; } = "";
    public string Area { get; set; } = "";
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string PublicDescription { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public OutageStatus Status { get; set; }

    public DateTime? CancelledOn { get; set; }

    public int AssignmentId { get; set; }
    public string Team { get; set; } = "";
    public DateTime AssignedOn { get; set; }
    public DateTime? EndedOn { get; set; }
    public string? EndNote { get; set; }
}

// GetForFieldAsync'in dış zarfı — atama listesi boş olsa bile ekip adı
// kaybolmasın diye.
public class FieldAssignmentsApiModel
{
    public string TeamName { get; set; } = "";
    public List<FieldAssignmentApiModel> Assignments { get; set; } = new();
}
