namespace SmartFault.Api.Dtos;

// Şifremi unuttum isteği gövdesi.
public class ForgotPasswordRequest
{
    public string Email { get; set; } = "";
}

// Issued=false: hesap yok/pasif ya da SMTP yapılandırılmamış. Durum kodu hep 200 —
// hesap enumeration'a karşı.
public class ForgotPasswordResponse
{
    public bool Issued { get; set; }
    public string? Token { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }
}
