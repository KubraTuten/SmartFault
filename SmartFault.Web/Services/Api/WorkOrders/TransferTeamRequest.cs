namespace SmartFault.Web.Services.Api;

// WorkOrdersController.TransferTeam isteği.
public class TransferTeamRequest
{
    public int EmployeeId { get; set; }
    public string? Note { get; set; }
}
