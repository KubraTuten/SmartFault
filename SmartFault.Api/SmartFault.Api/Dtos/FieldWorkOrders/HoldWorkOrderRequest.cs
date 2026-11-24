using SmartFault.Api.Enums;

namespace SmartFault.Api.Dtos;

public class HoldWorkOrderRequest
{
    public WorkOrderHoldReason Reason { get; set; }
    public string? Note { get; set; }
}
