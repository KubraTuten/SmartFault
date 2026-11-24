namespace SmartFault.Api.Dtos;

// POST /api/employees isteği. Email bilerek yok: login hesabı daveti Web'de kalıyor.
public class CreateEmployeeRequest
{
    public string Name { get; set; } = "";
    public string Team { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string Phone { get; set; } = "";
}
