namespace SmartFault.Web.Models;

// Kesintiye görevlendirilen saha ekibi. Atama bir kayıt olduğu için birden fazla ekip
// çalışabilir ve görev bitince satır silinmez; EndedOn dolu = kapandı.
public class OutageAssignment
{
    public int Id { get; set; }

    public string OutageId { get; set; } = "";
    public PlannedOutage? Outage { get; set; }

    // Atama anındaki ekip adının anlık kaydı; Employee sonradan ekip değiştirse de kalıcı.
    public string Team { get; set; } = "";

    // Görevi yürüten personel (opsiyonel). Employee silinirse atama korunur, alan null olur.
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime AssignedOn { get; set; }

    public DateTime? EndedOn { get; set; }
    public string? EndNote { get; set; }
}
