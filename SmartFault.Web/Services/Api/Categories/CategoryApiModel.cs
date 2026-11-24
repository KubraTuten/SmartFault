namespace SmartFault.Web.Services.Api;

// API'nin kategori yanıtı; entity'nin kopyası değil, JSON sözleşmesinin Web tarafı.
public class CategoryApiModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool Active { get; set; }
}
