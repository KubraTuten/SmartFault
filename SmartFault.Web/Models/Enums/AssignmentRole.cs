namespace SmartFault.Web.Models.Enums;

// Ekibin iş emrindeki rolü. Primary: işin sahibi, en fazla bir tane, tamamlayabilir/reddedebilir.
// Supporting: yardımcı ekip, not/malzeme girer ama tamamlayamaz/reddedemez.
public enum AssignmentRole
{
    Primary,
    Supporting
}
