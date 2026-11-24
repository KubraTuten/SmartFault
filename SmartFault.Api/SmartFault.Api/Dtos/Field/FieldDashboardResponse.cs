namespace SmartFault.Api.Dtos;

// GET /api/field/dashboard görev satırı — yalnızca birincil ekibin işleri.
public class FieldDashboardTaskItem
{
    public string Id { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime DueOn { get; set; }
    public string Priority { get; set; } = "";
    public string Status { get; set; } = "";
}

// Personel özeti ve görev listesini tek yanıtta birleştirir.
public class FieldDashboardResponse
{
    public string EmployeeName { get; set; } = "";
    public string Team { get; set; } = "";
    public string Status { get; set; } = "";
    public List<FieldDashboardTaskItem> Tasks { get; set; } = new();
}

// GET /api/field/map dış zarfı — ekip adı ve arıza listesi birlikte.
public class FieldMapResponse
{
    public string TeamName { get; set; } = "";
    public List<FaultSummary> Faults { get; set; } = new();
}

// GET /api/field/profile yanıtı — AppUser'ı değil Employee'yi düzenler.
public class FieldProfileResponse
{
    public string Name { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string? Team { get; set; }
    public string Status { get; set; } = "";
    public string Phone { get; set; } = "";
    public int ActiveOrders { get; set; }
    public int CompletedOrders { get; set; }
}

// PUT /api/field/profile isteği.
public class EditFieldProfileRequest
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
}
