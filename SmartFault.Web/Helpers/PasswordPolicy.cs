namespace SmartFault.Web.Helpers;

// Yeni ve değiştirilen şifreler için ortak şifre kurallarını uygular.
// Uzunluk, yaygın şifre ve kullanıcı bilgileriyle eşleşme kontrolü yapar.
public static class PasswordPolicy
{
    public const int MinimumLength = 8;

    // En yaygın ve tahmin edilmesi kolay şifreleri engeller.
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "password1", "password123", "passw0rd", "12345678", "123456789",
        "1234567890", "qwertyui", "qwerty123", "iloveyou", "admin123", "welcome1",
        "letmein1", "abc12345", "football", "baseball", "sunshine", "princess",
        "smartfault", "smartfault1", "smartfault123",
    };

    // Şifrenin belirlenen kurallara uygun olup olmadığını kontrol eder.
    public static bool Validate(string? password, string? email, string? name, out string error)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinimumLength)
        {
            error = $"Şifre en az {MinimumLength} karakter olmalıdır.";
            return false;
        }

        // Üst sınır: aşırı uzun şifreler PBKDF2 (100k iterasyon) maliyetini kötüye kullanabilir.
        if (password.Length > InputLimits.PasswordMax)
        {
            error = $"Şifre en fazla {InputLimits.PasswordMax} karakter olmalıdır.";
            return false;
        }

        if (CommonPasswords.Contains(password))
        {
            error = "Bu şifre çok yaygın — daha zor tahmin edilebilecek bir şey seçin.";
            return false;
        }

        // Şifre e-posta adresi veya e-postanın kullanıcı adı kısmı olmamalı.
        if (!string.IsNullOrWhiteSpace(email))
        {
            var localPart = email.Split('@')[0];
            if (string.Equals(password, email, StringComparison.OrdinalIgnoreCase)
                || string.Equals(password, localPart, StringComparison.OrdinalIgnoreCase))
            {
                error = "Şifre e-posta adresiniz olamaz.";
                return false;
            }
        }

        // Şifre kullanıcının adı olmamalı.
        if (!string.IsNullOrWhiteSpace(name)
            && string.Equals(password, name.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))
        {
            error = "Şifre kendi adınız olamaz.";
            return false;
        }

        error = "";
        return true;
    }
}