namespace SmartFault.Api.Dtos;

// POST api/auth/register yanıtı. Created=false: adres zaten kayıtlı, yeni hesap açılmadı;
// Web adresin sahibine "kayıt denendi" e-postası gönderir. Ekranda iki durum ayırt edilmez.
public class RegisterResponse
{
    public bool Created { get; set; }

    // Yalnızca Created=true iken dolu: e-posta doğrulama token'ı (ham, tek kullanımlık).
    public string? Token { get; set; }

    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
}

// POST api/auth/confirm-email gövdesi.
public class ConfirmEmailRequest
{
    public string Token { get; set; } = "";
}

// Success=false: token geçersiz, süresi dolmuş veya kullanılmış.
public class ConfirmEmailResponse
{
    public bool Success { get; set; }
}

// POST api/auth/resend-confirmation gövdesi.
public class ResendConfirmationRequest
{
    public string Email { get; set; } = "";
}

// Issued=false: adres doğrulama bekleyen bir hesaba ait değil. Durum kodu hep 200.
public class ResendConfirmationResponse
{
    public bool Issued { get; set; }
    public string? Token { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }
}
