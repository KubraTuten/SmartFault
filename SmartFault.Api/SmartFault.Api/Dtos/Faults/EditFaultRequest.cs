using System.Text.Json.Serialization;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Dtos;

// PUT /api/faults/{id}. Geocoding Web'de yapılır, buraya çözülmüş adres/koordinat gelir.
public class EditFaultRequest
{
    public int? CategoryId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Priority Priority { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}
