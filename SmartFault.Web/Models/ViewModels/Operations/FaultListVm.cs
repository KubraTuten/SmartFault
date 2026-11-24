using SmartFault.Web.Models.Enums;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Operations;

// Operations arıza listesi ve aktif filtreler.
public class FaultListVm
{
    public List<FaultApiModel> Faults { get; set; } = new();

    public string? Category { get; set; }
    public Priority? Priority { get; set; }
    public FaultStatus? Status { get; set; }

    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;

    // Filtreye uyan toplam arıza sayısı; sadece mevcut sayfadaki kayıtları içermez.
    public int Total { get; set; }

    // Filtre dropdown'ı için kategori isimleri.
    public List<string> Categories { get; set; } = new();
}