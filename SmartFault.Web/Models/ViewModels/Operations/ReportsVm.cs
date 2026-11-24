using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Operations;

// Operations Reports & Analytics (Areas/Operations/Reports/Index).
public class ReportsVm
{
    // Seçili tarih aralığı: "30g" | "90g" | "12ay" | "" (tüm zamanlar). Özet,
    // öncelik ve kategori bölümlerini etkiler; aylık trend ve ekip performansı
    // her zaman tüm zamanlar üzerinden gösterilir.
    public string SelectedRange { get; set; } = "";
    public string RangeLabel { get; set; } = "tüm zamanlar";

    public int FaultsLogged { get; set; }
    public int Resolved { get; set; }
    public double ResolvedPercent { get; set; }
    public int Unresolved { get; set; }

    public string[] MonthlyLabels { get; set; } = Array.Empty<string>();
    public int[] MonthlyReported { get; set; } = Array.Empty<int>();
    public int[] MonthlyResolved { get; set; } = Array.Empty<int>();

    public string[] PriorityLabels { get; set; } = Array.Empty<string>();
    public int[] PriorityCounts { get; set; } = Array.Empty<int>();

    public string[] CategoryLabels { get; set; } = Array.Empty<string>();
    public int[] CategoryCounts { get; set; } = Array.Empty<int>();

    public List<TeamPerformanceApiModel> TeamPerformance { get; set; } = new();
}
