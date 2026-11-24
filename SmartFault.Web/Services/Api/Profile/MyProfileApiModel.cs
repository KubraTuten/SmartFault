namespace SmartFault.Web.Services.Api;

// GET /api/profile yanıtı — Operations ve Customer'ın Home/Profile'ı paylaşır.
public class MyProfileApiModel
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime? LastActive { get; set; }
}
