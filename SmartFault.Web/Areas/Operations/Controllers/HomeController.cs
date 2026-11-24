using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Extensions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Operations;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

[Area("Operations")]
[Authorize(Roles = "Operations")]
public class HomeController : Controller
{
    private readonly IReportsApi _reportsApi;
    private readonly IFaultApi _faultApi;
    private readonly IWorkOrderApi _workOrderApi;
    private readonly ICategoryApi _categoryApi;
    private readonly INotificationApi _notificationApi;
    private readonly IProfileApi _profileApi;

    public HomeController(
        IReportsApi reportsApi, IFaultApi faultApi, IWorkOrderApi workOrderApi,
        ICategoryApi categoryApi, INotificationApi notificationApi, IProfileApi profileApi)
    {
        _reportsApi = reportsApi;
        _faultApi = faultApi;
        _workOrderApi = workOrderApi;
        _categoryApi = categoryApi;
        _notificationApi = notificationApi;
        _profileApi = profileApi;
    }

    private string ClientIp => HttpContext.GetClientIp();

    // Tüm dashboard verisi SmartFault.Api üzerinden.
    public async Task<IActionResult> Index()
    {
        var token = await HttpContext.GetTokenAsync("access_token");

        FaultSummaryApiModel? summary = null;
        FaultTrendApiModel? trend = null;
        FaultCountsApiModel? category = null;
        List<FaultApiModel> recentFaults = new();
        List<ActiveWorkOrderItemApiModel> activeWorkOrders = new();
        List<FaultApiModel> mapFaults = new();

        if (!string.IsNullOrEmpty(token))
        {
            var ct = HttpContext.RequestAborted;
            summary = await _reportsApi.GetSummaryAsync(token, ct: ct);
            trend = await _reportsApi.GetTrendByDayAsync(token, 7, ct);
            category = await _reportsApi.GetCountsByCategoryAsync(token, ct: ct);

            // En son bildirilen 5 arızayı getirir — GetForOperationsAsync zaten
            // ReportedOn'a göre azalan sıralı geliyor.
            var recentPage = await _faultApi.GetForOperationsAsync(token, null, null, null, 1, ct);
            recentFaults = recentPage?.Items.Take(5).ToList() ?? new();

            var active = await _workOrderApi.GetActiveAsync(token, 5, ct);
            activeWorkOrders = active ?? new();

            var map = await _faultApi.GetForMapAsync(token, null, null, null, ct);
            mapFaults = map ?? new();
        }

        if (summary is null || trend is null || category is null)
        {
            TempData["DashboardError"] = "Kontrol paneli istatistiklerinin bir kısmı şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
        }

        var vm = new OpsDashboardVm
        {
            TotalFaults = summary?.Total ?? 0,
            OpenFaults = summary?.Open ?? 0,
            CriticalFaults = summary?.Critical ?? 0,
            InProgress = summary?.InProgress ?? 0,
            Resolved = summary?.Resolved ?? 0,
            AvgResolution = "—",
            RecentFaults = recentFaults,
            ActiveWorkOrders = activeWorkOrders,
            MapFaults = mapFaults,
            TrendLabels = trend?.Labels ?? Array.Empty<string>(),
            TrendReported = trend?.Reported ?? Array.Empty<int>(),
            TrendResolved = trend?.Resolved ?? Array.Empty<int>(),
            CategoryLabels = category?.Labels ?? Array.Empty<string>(),
            CategoryCounts = category?.Counts ?? Array.Empty<int>()
        };

        // Not: faults/workOrders boşsa vm alanları 0/boş liste olur, view hata vermez.
        return View(vm);
    }

    // Kontrol panelinin özetini CSV'ye aktarır: KPI'lar, 7 günlük trend ve kategori dağılımı.
    // Listeler (son arızalar, aktif iş emirleri) bilerek dahil değil; kendi sayfaları var.
    public async Task<IActionResult> ExportCsv()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["DashboardError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var summary = await _reportsApi.GetSummaryAsync(token, ct: HttpContext.RequestAborted);
        var trend = await _reportsApi.GetTrendByDayAsync(token, 7, HttpContext.RequestAborted);
        var category = await _reportsApi.GetCountsByCategoryAsync(token, ct: HttpContext.RequestAborted);

        var trendReported = trend?.Reported ?? Array.Empty<int>();
        var trendResolved = trend?.Resolved ?? Array.Empty<int>();
        var categoryLabels = category?.Labels ?? Array.Empty<string>();
        var categoryCounts = category?.Counts ?? Array.Empty<int>();

        var csv = new StringBuilder();
        csv.AppendLine(Csv.Cell($"SmartFault Kontrol Paneli — {DateTime.Now:yyyy-MM-dd HH:mm}"));
        csv.AppendLine();

        csv.AppendLine("Özet,Değer");
        csv.Append(Csv.Cell("Toplam Arıza")).Append(',').Append(summary?.Total ?? 0).AppendLine();
        csv.Append(Csv.Cell("Açık")).Append(',').Append(summary?.Open ?? 0).AppendLine();
        csv.Append(Csv.Cell("Kritik (açık)")).Append(',').Append(summary?.Critical ?? 0).AppendLine();
        csv.Append(Csv.Cell("Devam Eden")).Append(',').Append(summary?.InProgress ?? 0).AppendLine();
        csv.Append(Csv.Cell("Giderilen")).Append(',').Append(summary?.Resolved ?? 0).AppendLine();
        csv.AppendLine();

        csv.AppendLine("Tarih,Bildirilen,Giderilen");
        var today = DateTime.Today;
        for (var i = 0; i < trendReported.Length; i++)
        {
            var day = today.AddDays(-(trendReported.Length - 1 - i));
            csv.Append(Csv.Cell(day.ToString("yyyy-MM-dd"))).Append(',')
               .Append(trendReported[i]).Append(',')
               .Append(trendResolved[i]).AppendLine();
        }
        csv.AppendLine();

        csv.AppendLine("Kategori,Adet");
        for (var i = 0; i < categoryLabels.Length; i++)
        {
            csv.Append(Csv.Cell(categoryLabels[i])).Append(',').Append(categoryCounts[i]).AppendLine();
        }

        await _reportsApi.LogDashboardExportAuditAsync(token, ClientIp, HttpContext.RequestAborted);

        return File(Csv.ToFileBytes(csv.ToString()), "text/csv",
            $"smartfault-kontrolpaneli-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
    }

    // Seçilen filtrelere göre haritada gösterilecek arızaları getirir.
    // Status seçilmezse çözülmüş arızalar gösterilmez.
    public async Task<IActionResult> Map(string? category, Priority? priority, FaultStatus? status)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        List<FaultApiModel> faults = new();

        if (!string.IsNullOrEmpty(token))
        {
            var result = await _faultApi.GetForMapAsync(token, category, priority, status, HttpContext.RequestAborted);
            if (result is null)
            {
                TempData["DashboardError"] = "Harita arızaları şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            }
            else
            {
                faults = result;
            }
        }
        else
        {
            TempData["DashboardError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
        }

        // Kategori filtresi API'den; ulaşılamazsa sayfa çalışır, yalnızca kategori kutusu boş kalır.
        var apiCategories = await _categoryApi.GetAllAsync(HttpContext.RequestAborted);
        ViewBag.Categories = apiCategories?.Select(c => c.Name).ToList() ?? new List<string>();
        ViewBag.SelectedCategory = category;
        ViewBag.SelectedPriority = priority;
        ViewBag.SelectedStatus = status;

        return View(faults);
    }

    public async Task<IActionResult> Notifications()
    {
        // Kullanıcıya özel + Operations rolüne ait bildirim ayrımı API'de (rol JWT'den).
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["NotificationError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<NotificationApiModel>());
        }

        var result = await _notificationApi.GetAllAsync(token, 50, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["NotificationError"] = "Bildirimler şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new List<NotificationApiModel>());
        }

        return View(result.Items);
    }

    // Profil bilgileri API üzerinden; Operations ve Customer aynı ucu paylaşır.
    public async Task<IActionResult> Profile()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized();
        }

        var result = await _profileApi.GetAsync(token, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (result.Result is not MyProfileApiModel profile)
        {
            TempData["ProfileError"] = result.ErrorMessage ?? "Profil bilgileri şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new MyProfileApiModel());
        }

        return View(profile);
    }

    // Kullanıcının ad ve telefon bilgilerini günceller.
    // E-posta adresi bu işlemde değiştirilmez.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile(string name, string phone, string countryCode = "")
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(phone))
        {
            TempData["ProfileError"] = "Ad ve telefon zorunludur.";
            return RedirectToAction(nameof(Profile));
        }

        if (name.Length > InputLimits.Name)
        {
            TempData["ProfileError"] = $"Ad en fazla {InputLimits.Name} karakter olabilir.";
            return RedirectToAction(nameof(Profile));
        }

        // Telefon E.164'e normalize edilir; geçersiz veya aşırı uzun değer reddedilir.
        if (!PhoneNumber.TryNormalize(countryCode, phone, out var normalizedPhone, out var phoneError))
        {
            TempData["ProfileError"] = phoneError;
            return RedirectToAction(nameof(Profile));
        }

        var result = await _profileApi.EditAsync(token, new EditProfileRequest { Name = name, Phone = normalizedPhone }, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["ProfileError"] = result.ErrorMessage ?? "Profil güncellenemedi. Lütfen tekrar deneyin.";
            return RedirectToAction(nameof(Profile));
        }

        TempData["ProfileSuccess"] = "Profil güncellendi.";
        return RedirectToAction(nameof(Profile));
    }
}
