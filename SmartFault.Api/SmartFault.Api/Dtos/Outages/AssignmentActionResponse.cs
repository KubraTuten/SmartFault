namespace SmartFault.Api.Dtos;

// Ekip atama/bitirme başarı yanıtı — Web'in mesajı için OutageId ve TeamName yeterli.
public class AssignmentActionResponse
{
    public string OutageId { get; set; } = "";
    public string TeamName { get; set; } = "";
}
