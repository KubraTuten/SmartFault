namespace SmartFault.Web.Services.Api;

// FaultsController.SubmitRating isteği.
public class SubmitRatingRequest
{
    public int? Rating { get; set; }
    public string? Comment { get; set; }
}
