namespace SmartFault.Api.Dtos;

// Oturum açmış kullanıcının kendi şifresini değiştirme isteği. ConfirmPassword
// burada yok — o saf bir UI kontrolü, Web zaten göndermeden önce karşılaştırıyor.
public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
}
