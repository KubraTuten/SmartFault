namespace SmartFault.Web.Services.Api;

// AdvanceStatus/CancelOrder/SyncFaultStatus gibi eylemlerin ortak yanıtı.
public class WorkOrderActionResponse
{
    public string Id { get; set; } = "";
    public string Message { get; set; } = "";
}
