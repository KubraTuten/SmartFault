namespace SmartFault.Api.Helpers;

// Serbest metin üst sınırları — Web'deki InputLimits.cs ile aynı değerler.
public static class InputLimits
{
    public const int Address = 500;
    public const int Description = 2000;

    public const int Name = 100;
    public const int Phone = 32;

    public const int RoleTitle = 80;
    public const int TeamName = 80;

    public const int Email = 256;

    public const int PasswordMax = 128;
}
