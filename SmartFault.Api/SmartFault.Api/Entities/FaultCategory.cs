namespace SmartFault.Api.Entities;

// Arıza kategorisi. Tablo adı DbSet adından gelir; şemanın sahibi Web'in migration'ları.
public class FaultCategory
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    // Pasif kategoriler arıza formundaki listede gösterilmez.
    public bool Active { get; set; } = true;

    // "Diğer" kategorisi seçilince arıza formu daha uzun açıklama ister.
    public const string Other = "Diğer";
}
