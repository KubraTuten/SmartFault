namespace SmartFault.Api.Dtos;

// Kesinti oluşturma/düzenleme başarı yanıtı; Web'in mesajı için Id ve Area yeterli.
public class OutageWriteResponse
{
    public string Id { get; set; } = "";
    public string Area { get; set; } = "";
}
