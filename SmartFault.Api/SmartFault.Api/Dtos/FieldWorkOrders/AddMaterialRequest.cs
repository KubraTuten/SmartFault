namespace SmartFault.Api.Dtos;

// Field'ın tek malzeme ekleme isteği; Operations'ın toplu LogMaterialsRequest'inden ayrı.
public class AddMaterialRequest
{
    public string? Material { get; set; }
}
