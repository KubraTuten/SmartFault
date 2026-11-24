namespace SmartFault.Web.Services.Api;

// PUT /api/profile isteği.
public class EditProfileRequest
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
}
