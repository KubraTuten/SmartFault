using System.Text.Json.Serialization;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Dtos;

// PUT /api/outages/{id}. Area/PublicDescription aynı gerekçeyle nullable.
public class EditOutageRequest
{
    public string? Area { get; set; }
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string? PublicDescription { get; set; }
    public string? InternalNote { get; set; }

    // Status metin olarak gelir; bu öznitelik dönüşümü yalnızca bu alana özel yapar.
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public OutageStatus Status { get; set; }
}
