namespace SmartFault.Api.Enums;

// DB'de metin olarak saklanır; Web'in aynı enum'uyla üye adları eşleşmeli.
// Primary: işin sahibi (en fazla bir tane, aktif). Supporting: yardımcı ekip.
public enum AssignmentRole
{
    Primary,
    Supporting
}
