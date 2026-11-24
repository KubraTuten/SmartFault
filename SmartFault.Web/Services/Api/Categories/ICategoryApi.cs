namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki kategori uç noktalarına erişim.
public interface ICategoryApi
{
    // null = API'ye ulaşılamadı; boş liste = ulaşıldı ama kategori yok. İkisi aynı olsaydı
    // API kapalıyken "kategori tanımlı değil" gibi yanlış izlenim verirdik.
    Task<IReadOnlyList<CategoryApiModel>?> GetAllAsync(CancellationToken ct = default);
}
