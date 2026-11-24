using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Operations;

// Operations kesinti listesi satırı; bucket (aktif/geçmiş) controller'da hesaplanır.
public class OutageRowVm
{
    public OutageDetailApiModel Outage { get; set; } = new();
    public OutageBucket Bucket { get; set; }

    // Halen sahada olan ekipler (EndedOn == null).
    public List<OutageAssignmentApiModel> ActiveAssignments { get; set; } = new();

    // Kapanmış görevler — kesinti bittikten sonra da saklanan atama geçmişi.
    public List<OutageAssignmentApiModel> PastAssignments { get; set; } = new();
}
