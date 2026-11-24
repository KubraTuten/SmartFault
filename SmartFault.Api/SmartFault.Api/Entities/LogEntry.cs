namespace SmartFault.Api.Entities;

// Denetim kaydı — "Logs" tablosu. `User` navigation, Logs okuma uçlarının
// satırları kullanıcı adıyla birlikte döndürebilmesi için var.
public class LogEntry
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }

    // Anonim işlemlerde null olabilir.
    public int? UserId { get; set; }
    public AppUser? User { get; set; }

    public string Action { get; set; } = "";
    public string Module { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public bool Success { get; set; } = true;
}
