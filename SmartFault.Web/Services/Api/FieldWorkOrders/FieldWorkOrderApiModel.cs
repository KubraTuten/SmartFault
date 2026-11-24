using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Priority/Status Web enum'ları olarak taşınır; badge partial'ları bu tipleri bekler.
public class FieldWorkOrderListItemApiModel
{
    public string Id { get; set; } = "";
    public string FaultId { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime DueOn { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Priority Priority { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderStatus Status { get; set; }
}

// GET /api/workorders/field yanıtının dış zarfı.
public class FieldWorkOrdersIndexApiModel
{
    public string TeamName { get; set; } = "";
    public List<FieldWorkOrderListItemApiModel> Items { get; set; } = new();
}

// GET /api/workorders/field/completed yanıtının dış zarfı.
public class PagedFieldWorkOrdersApiModel
{
    public List<FieldWorkOrderListItemApiModel> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
}

// Field detay dış zarfı; Operations'ın DTO'ları yeniden kullanılır.
public class FieldTaskDetailApiModel
{
    public WorkOrderDetailApiModel Order { get; set; } = new();
    public FaultApiModel Fault { get; set; } = new();

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AssignmentRole MyRole { get; set; }

    public List<WorkOrderNoteApiModel> Notes { get; set; } = new();
}
