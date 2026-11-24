using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Extensions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models.ViewModels.Operations;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

[Area("Operations")]
[Authorize(Roles = "Operations")]
public class ReportsController : Controller
{
    // Tüm istatistikler ve "dışa aktarıldı" denetim kaydı API üzerinden.
    private readonly IReportsApi _reportsApi;

    public ReportsController(IReportsApi reportsApi)
    {
        _reportsApi = reportsApi;
    }

    private string ClientIp => HttpContext.GetClientIp();

    // Tarih aralığı seçicisini "since" tarihine çevirir. Aylık trend ve ekip performansı
    // her zaman tüm zamanlar üzerinden gösterilir.
    private static (DateTime? Since, string Label, string Key) ParseRange(string? range) => range switch
    {
        "30g" => (DateTime.Today.AddDays(-30), "son 30 gün", "30g"),
        "90g" => (DateTime.Today.AddDays(-90), "son 90 gün", "90g"),
        "12ay" => (DateTime.Today.AddMonths(-12), "son 12 ay", "12ay"),
        _ => ((DateTime?)null, "tüm zamanlar", ""),
    };

    // Çağrılardan biri başarısız olursa o bölüm sıfır/boş gösterilir ve tek bir uyarı çıkar.
    public async Task<IActionResult> Index(string? range)
    {
        var (since, label, key) = ParseRange(range);

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["ReportsError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new ReportsVm { SelectedRange = key, RangeLabel = label });
        }

        var vm = await BuildReportsVmAsync(token, since, label, key);
        return View(vm);
    }

    // Raporlar sayfasının tamamını CSV'ye aktarır: Özet, Aylık Trend, Öncelik, Kategori, Ekip.
    public async Task<IActionResult> ExportCsv(string? range)
    {
        var (since, label, key) = ParseRange(range);

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["ReportsError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { range });
        }

        var vm = await BuildReportsVmAsync(token, since, label, key);
        var inv = CultureInfo.InvariantCulture;

        var csv = new StringBuilder();
        csv.AppendLine(Csv.Cell($"SmartFault Raporlar — {DateTime.Now:yyyy-MM-dd HH:mm} (aralık: {label})"));
        csv.AppendLine();

        csv.AppendLine("Özet,Değer");
        csv.Append(Csv.Cell("Kaydedilen Arıza")).Append(',').Append(vm.FaultsLogged).AppendLine();
        csv.Append(Csv.Cell("Giderilen")).Append(',').Append(vm.Resolved).AppendLine();
        csv.Append(Csv.Cell("Giderilme %")).Append(',').Append(vm.ResolvedPercent.ToString(inv)).AppendLine();
        csv.Append(Csv.Cell("Giderilmeyen")).Append(',').Append(vm.Unresolved).AppendLine();
        csv.AppendLine();

        csv.AppendLine("Ay,Bildirilen,Giderilen");
        for (var i = 0; i < vm.MonthlyLabels.Length; i++)
        {
            csv.Append(Csv.Cell(vm.MonthlyLabels[i])).Append(',')
               .Append(vm.MonthlyReported[i]).Append(',')
               .Append(vm.MonthlyResolved[i]).AppendLine();
        }
        csv.AppendLine();

        csv.AppendLine("Öncelik,Adet");
        for (var i = 0; i < vm.PriorityLabels.Length; i++)
        {
            csv.Append(Csv.Cell(vm.PriorityLabels[i])).Append(',').Append(vm.PriorityCounts[i]).AppendLine();
        }
        csv.AppendLine();

        csv.AppendLine("Kategori,Adet");
        for (var i = 0; i < vm.CategoryLabels.Length; i++)
        {
            csv.Append(Csv.Cell(vm.CategoryLabels[i])).Append(',').Append(vm.CategoryCounts[i]).AppendLine();
        }
        csv.AppendLine();

        csv.AppendLine("Ekip,Tamamlanan,Aktif,Müşteri Puanı,Puan Sayısı");
        foreach (var t in vm.TeamPerformance)
        {
            csv.Append(Csv.Cell(t.Team)).Append(',')
               .Append(t.Completed).Append(',')
               .Append(t.Active).Append(',')
               .Append(Csv.Cell(t.AvgRating is double a ? a.ToString("0.0", inv) : "—")).Append(',')
               .Append(t.RatedCount).AppendLine();
        }

        await _reportsApi.LogReportsExportAuditAsync(token, label, ClientIp, HttpContext.RequestAborted);

        return File(Csv.ToFileBytes(csv.ToString()), "text/csv",
            $"smartfault-raporlar-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
    }

    // Index ve ExportCsv'nin ortak toplama mantığı; başarısız çağrılar boş/sıfır varsayılanla devam eder.
    private async Task<ReportsVm> BuildReportsVmAsync(string token, DateTime? since, string label, string key)
    {
        var ct = HttpContext.RequestAborted;

        var summary = await _reportsApi.GetSummaryAsync(token, since, ct);
        var monthly = await _reportsApi.GetTrendByMonthAsync(token, 6, ct);
        var priority = await _reportsApi.GetCountsByPriorityAsync(token, since, ct);
        var category = await _reportsApi.GetCountsByCategoryAsync(token, since, ct);
        var teamPerformance = await _reportsApi.GetTeamPerformanceAsync(token, ct);

        if (summary is null || monthly is null || priority is null || category is null || teamPerformance is null)
        {
            TempData["ReportsError"] = "Rapor verilerinin bir kısmı şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
        }

        return new ReportsVm
        {
            SelectedRange = key,
            RangeLabel = label,
            FaultsLogged = summary?.Total ?? 0,
            Resolved = summary?.Resolved ?? 0,
            ResolvedPercent = summary is null || summary.Total == 0 ? 0 : Math.Round(summary.Resolved * 100.0 / summary.Total, 1),
            Unresolved = summary?.Open ?? 0,
            MonthlyLabels = monthly?.Labels ?? Array.Empty<string>(),
            MonthlyReported = monthly?.Reported ?? Array.Empty<int>(),
            MonthlyResolved = monthly?.Resolved ?? Array.Empty<int>(),
            PriorityLabels = priority?.Labels ?? Array.Empty<string>(),
            PriorityCounts = priority?.Counts ?? Array.Empty<int>(),
            CategoryLabels = category?.Labels ?? Array.Empty<string>(),
            CategoryCounts = category?.Counts ?? Array.Empty<int>(),
            TeamPerformance = teamPerformance ?? new List<TeamPerformanceApiModel>()
        };
    }
}
