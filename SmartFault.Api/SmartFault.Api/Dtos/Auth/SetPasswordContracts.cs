using System.Text.Json.Serialization;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Dtos;

// GET api/auth/reset-token/validate yanıtı — token'ı tüketmez, yalnızca
// görüntüleme için doğrular.
public class ValidateResetTokenResponse
{
    public bool Valid { get; set; }
    public string? DisplayName { get; set; }
}

// POST api/auth/set-password gövdesi. ConfirmPassword burada yok — saf bir UI
// kontrolü, Web zaten göndermeden önce karşılaştırıyor.
public class SetPasswordRequest
{
    public string Token { get; set; } = "";

    // Enum tel üzerinde metin olarak taşınır ("Activation"/"PasswordReset").
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AccountTokenPurpose Purpose { get; set; }

    public string NewPassword { get; set; } = "";
}

// Uç her zaman 200 döner: Invalid=true token geçersiz; Success=false ama Invalid=false ise
// şifre politikaya uymadı, DisplayName ve ErrorMessage doludur.
public class SetPasswordResponse
{
    public bool Success { get; set; }
    public bool Invalid { get; set; }
    public string? DisplayName { get; set; }
    public string? ErrorMessage { get; set; }
}
