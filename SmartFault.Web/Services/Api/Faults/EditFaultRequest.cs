using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// PUT /api/faults/{id} isteği.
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
