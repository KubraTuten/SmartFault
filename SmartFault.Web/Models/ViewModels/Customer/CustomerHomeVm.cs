using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Customer;

// Customer portal dashboard (Areas/Customer/Home/Index).
public class CustomerHomeVm
{
    public string CustomerName { get; set; } = "";
    public int Total { get; set; }
    public int Open { get; set; }
    public int Resolved { get; set; }
    public List<FaultApiModel> MyFaults { get; set; } = new();
    public List<NotificationApiModel> Notifications { get; set; } = new();
}
