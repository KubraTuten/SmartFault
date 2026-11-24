using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Customer;

// Customer portal kesinti listesi; InternalNote gibi iç alanlar API zaten göndermediği için burada yok.
public class CustomerOutagesVm
{
    public List<OutageApiModel> Active { get; set; } = new();
    public List<OutageApiModel> Upcoming { get; set; } = new();
    public List<OutageApiModel> Completed { get; set; } = new();
    public List<OutageApiModel> Cancelled { get; set; } = new();

    public bool IsEmpty =>
        Active.Count == 0 && Upcoming.Count == 0 && Completed.Count == 0 && Cancelled.Count == 0;
}
