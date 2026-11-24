using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// FieldWorkOrdersController.Hold isteği.
public class HoldWorkOrderRequest
{
    public WorkOrderHoldReason Reason { get; set; }
    public string? Note { get; set; }
}
