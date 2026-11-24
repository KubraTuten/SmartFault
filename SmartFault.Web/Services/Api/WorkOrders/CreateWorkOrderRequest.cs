namespace SmartFault.Web.Services.Api;

// WorkOrdersController.Create'e giden istek gövdesi.
public class CreateWorkOrderRequest
{
    public string? FaultId { get; set; }
    public int? EmployeeId { get; set; }
    public DateTime DueOn { get; set; }
    public string? Notes { get; set; }
}
