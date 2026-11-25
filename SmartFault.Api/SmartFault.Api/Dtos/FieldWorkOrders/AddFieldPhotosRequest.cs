namespace SmartFault.Api.Dtos;

// Saha ekibinin iş emrine eklediği fotoğrafların adresleri. Dosyalar Web'de kaydedilir.
public class AddFieldPhotosRequest
{
    public List<string> PhotoUrls { get; set; } = new();
}
