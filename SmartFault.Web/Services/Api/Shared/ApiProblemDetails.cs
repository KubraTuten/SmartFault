namespace SmartFault.Web.Services.Api;

// API'nin 400/404 gövdesini okumak için düz bir POCO.
public class ApiProblemDetails
{
    public string? Detail { get; set; }
}
