namespace SmartFault.Api.Enums;

// DB'de metin olarak saklanır; Web'in aynı enum'uyla üye adları eşleşmeli.
// Activation 72 saat, PasswordReset 1 saat; ikisi de aynı parola belirleme yolunu kullanır.
public enum AccountTokenPurpose
{
    Activation,
    PasswordReset
}
