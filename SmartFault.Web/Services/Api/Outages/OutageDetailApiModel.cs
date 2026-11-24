using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Operations kaydı: InternalNote ve iptal sebebini de taşır, uç Operations'a korumalı.
public class OutageDetailApiModel
{
    public string Id { get; set; } = "";
    public string Area { get; set; } = "";
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string PublicDescription { get; set; } = "";
    public string? InternalNote { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public OutageStatus Status { get; set; }

    public DateTime? CancelledOn { get; set; }
    public string? CancellationReason { get; set; }

    public List<OutageAssignmentApiModel> Assignments { get; set; } = new();
}

/* Tek bir ekip ataması. EmployeeId/Employee bilerek yok — Operations'ın
   kesinti listesi yalnızca Team adını gösteriyor (bkz. Index.cshtml). */
public class OutageAssignmentApiModel
{
    public int Id { get; set; }
    public string Team { get; set; } = "";
    public DateTime AssignedOn { get; set; }
    public DateTime? EndedOn { get; set; }
    public string? EndNote { get; set; }
}
