using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Extensions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Field;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Field.Controllers;

// Tüm action'lar SmartFault.Api üzerinden; bu controller _context kullanmaz.
[Area("Field")]
[Authorize(Roles = "Field")]
public class HomeController : Controller
{
    private readonly IFieldApi _fieldApi;
    private readonly INotificationApi _notificationApi;

    public HomeController(IFieldApi fieldApi, INotificationApi notificationApi)
    {
        _fieldApi = fieldApi;
        _notificationApi = notificationApi;
    }

    public async Task<IActionResult> Index()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldApi.GetDashboardAsync(token, HttpContext.RequestAborted);

        // Personel bulunamadı — Web'in orijinal davranışıyla AYNI: Login'e yönlendir.
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        if (result.Result is not FieldDashboardApiModel dashboard)
        {
            TempData["DashboardError"] = result.ErrorMessage ?? "Kontrol paneli şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new FieldDashboardVm());
        }

        var realCompletedCount = dashboard.Tasks.Count(w => w.Status == WorkOrderStatus.Completed);

        return View(new FieldDashboardVm
        {
            EmployeeName = dashboard.EmployeeName,
            Team = dashboard.Team,
            Available = dashboard.Status != EmployeeStatus.Offline,
            CriticalAlert = dashboard.Tasks.FirstOrDefault(w => w.Priority == Priority.Critical && w.Status.IsOpen()),
            Tasks = dashboard.Tasks,
            CompletedTotal = realCompletedCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAvailability()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldApi.ToggleAvailabilityAsync(token, HttpContext.RequestAborted);

        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        if (!result.Success)
        {
            TempData["DashboardError"] = result.ErrorMessage ?? "Uygunluk durumu değiştirilemedi. Lütfen daha sonra tekrar deneyin.";
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Map()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldApi.GetMapAsync(token, HttpContext.RequestAborted);

        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        if (result.Result is not FieldMapApiModel map)
        {
            TempData["DashboardError"] = result.ErrorMessage ?? "Harita arızaları şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            ViewData["TeamName"] = "";
            return View(new List<FaultApiModel>());
        }

        ViewData["TeamName"] = map.TeamName;
        return View(map.Faults);
    }

    public async Task<IActionResult> Notifications()
    {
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

    // Field profili Employee'yi düzenler; Operations/Customer'ın paylaştığı profil ucundan ayrı.
    public async Task<IActionResult> Profile()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldApi.GetProfileAsync(token, HttpContext.RequestAborted);

        if (result.NoEmployee)
        {
            // Bulunamazsa rastgele başka bir Employee döndürülmez — net
            // biçimde NotFound döner.
            return NotFound();
        }

        if (result.Result is not FieldProfileApiModel profile)
        {
            TempData["ProfileError"] = result.ErrorMessage ?? "Profil bilgileri şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new FieldProfileApiModel());
        }

        return View(profile);
    }

    // Employee.Name/Phone günceller; bağlı login hesabıyla senkron tutma mantığı API'de.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile(string name, string phone, string countryCode = "")
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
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

        var result = await _fieldApi.EditProfileAsync(token, new EditFieldProfileRequest { Name = name, Phone = normalizedPhone }, HttpContext.RequestAborted);

        if (result.NoEmployee)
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
