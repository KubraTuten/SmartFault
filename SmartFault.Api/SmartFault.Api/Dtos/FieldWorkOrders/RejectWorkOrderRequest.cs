using SmartFault.Api.Enums;

namespace SmartFault.Api.Dtos;

public class RejectWorkOrderRequest
{
    public WorkOrderRejectionReason Reason { get; set; }
    public string? Note { get; set; }
}
