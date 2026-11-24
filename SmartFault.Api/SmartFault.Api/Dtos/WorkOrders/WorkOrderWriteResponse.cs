namespace SmartFault.Api.Dtos;

// EmployeeName var çünkü Web'in başarı mesajı personel adını gösteriyor.
public class WorkOrderWriteResponse
{
    public string Id { get; set; } = "";
    public string? EmployeeName { get; set; }
}
