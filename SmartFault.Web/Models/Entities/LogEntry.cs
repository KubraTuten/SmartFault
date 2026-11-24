namespace SmartFault.Web.Models;

public class LogEntry
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }

    //  AppUser'a gerçek FK. Sistem tarafından yapılan
    // (kullanıcısız) loglar için null bırakılabilir.
    public int? UserId { get; set; }
    public AppUser? User { get; set; }

    public string Action { get; set; } = "";
    public string Module { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public bool Success { get; set; } = true;
}
