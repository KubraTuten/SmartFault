namespace SmartFault.Api.Dtos;

// POST /api/faults/{id}/rate istek gövdesi. Rating bilerek nullable — "bu
// istekte yıldız gönderilmedi, yalnızca yorum var" anlamına gelir.
public class SubmitRatingRequest
{
    public int? Rating { get; set; }
    public string? Comment { get; set; }
}
