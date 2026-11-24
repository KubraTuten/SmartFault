namespace SmartFault.Web.Models.Enums;

// AccountToken'ın amacı; DB'de metin olarak saklanır.
// Activation 72 saat (ilk parola, hesap etkinleşir), PasswordReset 1 saat.
public enum AccountTokenPurpose
{
    Activation,
    PasswordReset
}
