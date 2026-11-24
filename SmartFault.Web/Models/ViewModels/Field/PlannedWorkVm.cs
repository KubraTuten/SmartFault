using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Field;

// Field portal kesinti satırı/detayı; yalnızca oturum açan kullanıcının ekibine ait atama gelir.
public class PlannedWorkVm
{
    public FieldAssignmentApiModel Assignment { get; set; } = new();
    public OutageBucket Bucket { get; set; }

    public bool IsDone => Assignment.EndedOn is not null;
}
