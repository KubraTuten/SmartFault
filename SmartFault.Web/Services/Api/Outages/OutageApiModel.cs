using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// API'nin kesinti kaydı; InternalNote yok, API zaten göndermiyor.
// Status Web'in kendi OutageStatus'unu kullanır, JsonStringEnumConverter ile metinden okunur.
public class OutageApiModel
{
    public string Id { get; set; } = "";
    public string Area { get; set; } = "";
    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }
    public string PublicDescription { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public OutageStatus Status { get; set; }
}
