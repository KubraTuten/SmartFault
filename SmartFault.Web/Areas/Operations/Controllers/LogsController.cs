using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Extensions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

// Denetim kaydı listesi + CSV export API üzerinden; salt okunur bir ekran.
// CSV metnini kuran kod burada kalır, "dışa aktarıldı" denetim kaydı API'de yazılır.
[Area("Operations")]
[Authorize(Roles = "Operations")]
public class LogsController : Controller
{
    private readonly ILogsApi _logsApi;

    public LogsController(ILogsApi logsApi)
    {
        _logsApi = logsApi;
    }

    private string ClientIp => HttpContext.GetClientIp();

    // Modül, başarı durumu ve arama metnine göre filtreli, sayfalı liste.
    public async Task<IActionResult> Index(string? module, bool? success, string? q, int page = 1)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["LogsError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<LogEntrySummaryApiModel>());
        }

        var result = await _logsApi.GetAllAsync(token, module, success, q, page, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["LogsError"] = "Sistem kayıtları şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new List<LogEntrySummaryApiModel>());
        }

        ViewBag.Modules = result.Modules;
        ViewData["SelectedModule"] = module;
        ViewData["SelectedSuccess"] = success;
        ViewData["Query"] = q;
        ViewData["TotalCount"] = result.TotalCount;

        ViewData["Page"] = result.Page;
        ViewData["TotalPages"] = result.TotalPages;

        return View(result.Items);
    }

    // Filtrelere uyan tüm kayıtlar CSV olarak; sayfalama uygulanmaz.
    public async Task<IActionResult> ExportCsv(string? module, bool? success, string? q)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["LogsError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var logs = await _logsApi.GetExportAsync(token, module, success, q, HttpContext.RequestAborted);
        if (logs is null)
        {
            TempData["LogsError"] = "Sistem kayıtları şu anda dışa aktarılamıyor. Lütfen daha sonra tekrar deneyin.";
            return RedirectToAction(nameof(Index));
        }

        var csv = new StringBuilder();
        csv.AppendLine("Zaman,Kullanıcı,İşlem,Modül,IP Adresi,Sonuç");

        foreach (var l in logs)
        {
            csv.Append(Csv.Cell(l.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"))).Append(',')
               .Append(Csv.Cell(l.UserName ?? "Misafir / bilinmiyor")).Append(',')
               .Append(Csv.Cell(l.Action)).Append(',')
               .Append(Csv.Cell(l.Module)).Append(',')
               .Append(Csv.Cell(l.IpAddress)).Append(',')
               .Append(Csv.Cell(l.Success ? "Başarılı" : "Başarısız"))
               .AppendLine();
        }

        // Dışa aktarma işlemini de audit log'a kaydeder.
        await _logsApi.LogExportAuditAsync(token, logs.Count, ClientIp, HttpContext.RequestAborted);

        return File(Csv.ToFileBytes(csv.ToString()), "text/csv",
            $"smartfault-logs-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
    }
}
