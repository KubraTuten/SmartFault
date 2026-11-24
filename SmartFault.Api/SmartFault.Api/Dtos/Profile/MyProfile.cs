namespace SmartFault.Api.Dtos;

// GET /api/profile — Operations ve Customer paylaşır; hassas alanlar bilerek yok.
public class MyProfileResponse
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime? LastActive { get; set; }
}

// PUT /api/profile. Email yok — her iki ekranda da readonly.
public class EditProfileRequest
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
}
