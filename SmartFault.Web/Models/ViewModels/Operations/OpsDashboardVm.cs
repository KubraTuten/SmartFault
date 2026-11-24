using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Models.ViewModels.Operations;

// Operations portal dashboard (Areas/Operations/Home/Index).
// RecentFaults/ActiveWorkOrders/MapFaults entity değil, API'den gelen düz modeller.
public class OpsDashboardVm
{
    public int TotalFaults { get; set; }
    public int OpenFaults { get; set; }
    public int CriticalFaults { get; set; }
    public int InProgress { get; set; }
    public int Resolved { get; set; }
    public string AvgResolution { get; set; } = "—";

    public List<FaultApiModel> RecentFaults { get; set; } = new();
    public List<ActiveWorkOrderItemApiModel> ActiveWorkOrders { get; set; } = new();
    public List<FaultApiModel> MapFaults { get; set; } = new();

    // Chart.js'e beslenen gerçek veri
    public string[] TrendLabels { get; set; } = Array.Empty<string>();
    public int[] TrendReported { get; set; } = Array.Empty<int>();
    public int[] TrendResolved { get; set; } = Array.Empty<int>();
    public string[] CategoryLabels { get; set; } = Array.Empty<string>();
    public int[] CategoryCounts { get; set; } = Array.Empty<int>();
}
