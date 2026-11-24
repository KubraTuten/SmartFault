using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Operations Dashboard'ın "Aktif İş Emirleri" tablosundaki bir satır.
public class ActiveWorkOrderItemApiModel
{
    public string Id { get; set; } = "";
    public string FaultId { get; set; } = "";
    public string Team { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Priority Priority { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderStatus Status { get; set; }

    public DateTime DueOn { get; set; }
}
