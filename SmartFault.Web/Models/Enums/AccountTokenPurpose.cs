namespace SmartFault.Web.Models.Enums;

// AccountToken'ın amacı; DB'de metin olarak saklanır.
// Activation 72 saat (ilk parola, hesap etkinleşir), PasswordReset 1 saat.
public enum AccountTokenPurpose
{
    Activation,
    PasswordReset,

    // Müşteri kaydında e-posta doğrulaması (24 saat). Parola istemez; set-password'de kabul edilmez.
    EmailConfirmation
}
