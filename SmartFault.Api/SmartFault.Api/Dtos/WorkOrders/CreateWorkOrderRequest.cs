namespace SmartFault.Api.Dtos;

// FaultId nullable: non-nullable olsaydı [ApiController] kendi 400'ünü üretir,
// "Lütfen bir arıza seçin." mesajımızı hiç gösteremezdik.
public class CreateWorkOrderRequest
{
    public string? FaultId { get; set; }
    public int? EmployeeId { get; set; }
    public DateTime DueOn { get; set; }
    public string? Notes { get; set; }
}
