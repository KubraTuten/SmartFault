using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// FieldWorkOrdersController.Reject isteği.
public class RejectWorkOrderRequest
{
    public WorkOrderRejectionReason Reason { get; set; }
    public string? Note { get; set; }
}
