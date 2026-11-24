namespace SmartFault.Web.Helpers;

// Serbest metin üst sınırları; ViewModel DataAnnotations ve controller kontrolleri buradan okur.
public static class InputLimits
{
    public const int Name = 100;
    public const int Email = 256;

    // Ham telefon form girişi (boşluk, +, parantez dahil). Saklanan E.164 zaten daha kısadır.
    public const int Phone = 32;

    public const int RoleTitle = 80;
    public const int TeamName = 80;
    public const int Address = 500;

    // Adresin en az bir mahalle/cadde bilgisi taşıması için asgari uzunluk.
    // "bizim ev", "okulun yanı" gibi girdileri form gönderilmeden eler.
    public const int AddressMin = 12;

    public const int Description = 2000;

    // Mevcut şifre kuralları korunur; yalnızca üst sınır eklenir (uzun şifre = PBKDF2 yükü).
    public const int PasswordMax = 128;
}
