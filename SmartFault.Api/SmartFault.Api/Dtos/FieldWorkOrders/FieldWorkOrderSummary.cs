namespace SmartFault.Api.Dtos;

// Field liste satırı: FaultId ve DueOn var, Team yok (ekip adı zaten sayfa başlığında).
public class FieldWorkOrderListItem
{
    public string Id { get; set; } = "";
    public string FaultId { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime DueOn { get; set; }
    public string Priority { get; set; } = "";
    public string Status { get; set; } = "";
}

// GET /api/workorders/field'in dış zarfı.
public class FieldWorkOrdersIndexResponse
{
    public string TeamName { get; set; } = "";
    public List<FieldWorkOrderListItem> Items { get; set; } = new();
}

// GET /api/workorders/field/completed'in dış zarfı.
public class PagedFieldWorkOrders
{
    public List<FieldWorkOrderListItem> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
}

// GET /api/workorders/field/{id} dış zarfı; Operations'ın DTO'larını yeniden kullanır.
public class FieldTaskDetail
{
    public WorkOrderDetail Order { get; set; } = new();
    public FaultSummary Fault { get; set; } = new();
    public string MyRole { get; set; } = "";
    public List<WorkOrderNoteSummary> Notes { get; set; } = new();
}
