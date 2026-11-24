namespace SmartFault.Api.Dtos;

// Note nullable — doğrulama action içinde elle yapılıyor.
public class CompleteAssignmentRequest
{
    public string? Note { get; set; }
}
