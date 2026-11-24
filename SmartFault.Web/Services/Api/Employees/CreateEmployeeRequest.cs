namespace SmartFault.Web.Services.Api;

// POST /api/employees isteği. Email bilerek yok — opsiyonel login daveti
// Web'de IAccountInvitationService üzerinden ayrı bir çağrıyla yapılıyor.
public class CreateEmployeeRequest
{
    public string Name { get; set; } = "";
    public string Team { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string Phone { get; set; } = "";
}
