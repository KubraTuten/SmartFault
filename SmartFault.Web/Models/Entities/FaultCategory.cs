namespace SmartFault.Web.Models;


// Kategoriler sabit liste değil bu tablo üzerinden yönetilir; panelden ekle/kaldır yapılabilir.
public class FaultCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool Active { get; set; } = true;

    // "Diğer" seçilince form daha uzun açıklama ister; bu ada bağlı davranış tek sabitte tutulur.
    public const string Other = "Diğer";
}
