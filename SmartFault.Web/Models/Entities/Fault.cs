using SmartFault.Web.Models.Enums;
namespace SmartFault.Web.Models;

public class Fault
{
    public string Id { get; set; } = "";
    public DateTime ReportedOn { get; set; }

    // FaultCategory tablosuna gerçek FK.
    public int? CategoryId { get; set; }
    public FaultCategory? Category { get; set; }

    public string Description { get; set; } = "";

    // Konum yalnızca serbest metin adres olarak tutulur (ilçe/bölge kavramı kaldırıldı).
    public string Address { get; set; } = "";
    public int? UserId { get; set; }

    // Gerçek coğrafi konum (WGS 84); "konum yok" ile "0,0 koordinatı" karışmasın diye nullable.
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public Priority Priority { get; set; }
    public FaultStatus Status { get; set; }

    // Bilerek string: görevlendirme anındaki ekip adının anlık kaydı, Employee.Team değişse de kalıcı.
    public string AssignedTeam { get; set; } = "Unassigned";

    public string ReporterName { get; set; } = "";
    public string ReporterPhone { get; set; } = "";

    // Tek ImageUrl yerine gerçek one-to-many ilişki — bir arızaya 0-5 fotoğraf eklenebilir.
    public List<FaultPhoto> Photos { get; set; } = new();

    public AiAnalysis? Ai { get; set; }
    public int? Rating { get; set; }                // optional service rating (1-5)
    public string? RatingComment { get; set; }
}
