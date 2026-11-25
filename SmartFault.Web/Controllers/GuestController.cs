using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartFault.Web.Extensions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Shared;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Controllers;

public class GuestController : Controller
{
    private readonly IFaultPhotoService _photos;
    private readonly IGeocodingService _geocoding;
    private readonly ICategoryApi _categoryApi;
    private readonly IFaultApi _faultApi;

    public GuestController(
        IFaultPhotoService photos, IGeocodingService geocoding, ICategoryApi categoryApi, IFaultApi faultApi)
    {
        _photos = photos;
        _geocoding = geocoding;
        _categoryApi = categoryApi;
        _faultApi = faultApi;
    }

    [HttpGet]
    public async Task<IActionResult> ReportFault()
    {
        var vm = new ReportFaultVm();

        // Kategoriler artik veritabanindan degil SmartFault.Api uzerinden geliyor.
        var categories = await _categoryApi.GetAllAsync(HttpContext.RequestAborted);

        if (categories is null)
        {
            // API'ye ulaşılamadı. Kategori zorunlu olduğu için form gönderilemez; nedeni kullanıcıya söylenir.
            ModelState.AddModelError(string.Empty,
                "Kategori listesi şu anda alınamadı. Lütfen birazdan tekrar deneyin.");
        }
        else
        {
            vm.Categories = categories.Select(c => c.Name).ToList();
        }

        return View(vm);
    }

    // Misafir bildirimlerinde otomatik ve sınırsız isteklerle disk/veritabanı tüketimini önler.
    [EnableRateLimiting("guest-report")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportFault(ReportFaultVm vm)
    {
        var categories = await _categoryApi.GetAllAsync(HttpContext.RequestAborted);

        if (categories is null)
        {
            // API'siz devam edilse arıza kategorisiz kaydedilirdi; eksik veri üretmek yerine işlem durur.
            ModelState.AddModelError(string.Empty,
                "Kategori listesi şu anda alınamadı, bildiriminiz kaydedilemedi. Lütfen birazdan tekrar deneyin.");
            return View(vm);
        }

        vm.Categories = categories.Select(c => c.Name).ToList();

        // Misafir kullanıcının bildirimi sonradan takip edebilmesi için telefon zorunludur.
        if (string.IsNullOrWhiteSpace(vm.ContactPhone))
        {
            ModelState.AddModelError(nameof(vm.ContactPhone), "Bildiriminizi sonradan takip edebilmeniz için telefon numarası zorunludur.");
        }

        // Telefon E.164'e normalize edilir; geçersiz veya aşırı uzun değer reddedilir.
        var normalizedPhone = "";
        if (!string.IsNullOrWhiteSpace(vm.ContactPhone)
            && !PhoneNumber.TryNormalize(vm.CountryCode, vm.ContactPhone, out normalizedPhone, out var phoneError))
        {
            ModelState.AddModelError(nameof(vm.ContactPhone), phoneError);
        }

        // "Diğer" seçildiğinde arızanın açıklanabilmesi için yeterli bilgi istenir.
        if (vm.Category == FaultCategory.Other && vm.Description.Trim().Length < 20)
        {
            ModelState.AddModelError(nameof(vm.Description), $"\"{FaultCategory.Other}\" kategorisini seçtiğinizde arızayı daha ayrıntılı (en az bir cümle) açıklayın.");
        }

        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        // Id burada, fotoğraf klasörü için, DB satırından önce üretilir —
        // Create isteği bu Id'yi taşır.
        var faultId = "FLT-" + Guid.NewGuid().ToString("N")[..8].ToUpper();

        // Fotoğraflar Fault.Id üretildikten sonra kaydedilir; biri bile geçersizse hiçbiri kaydedilmez
        // ve arıza kaydı da oluşturulmaz.
        var photoResult = await _photos.SaveAsync(faultId, vm.Photos);
        if (photoResult.Rejected.Count > 0)
        {
            foreach (var reason in photoResult.Rejected)
            {
                ModelState.AddModelError(string.Empty, reason);
            }
            return View(vm);
        }

        // İğne konduysa o koordinat kullanılır, yoksa yazılan adres geocode edilir.
        // Dış servis hatası bildirimi engellemez; arıza kaydı yine de oluşturulur.
        var address = vm.Address ?? "";
        double? latitude = null, longitude = null;
        if (vm.HasValidPin)
        {
            latitude = vm.LatitudeValue;
            longitude = vm.LongitudeValue;

            if (string.IsNullOrWhiteSpace(address))
            {
                var resolved = await _geocoding.ReverseGeocodeAsync(
                    latitude!.Value, longitude!.Value, HttpContext.RequestAborted);
                if (!string.IsNullOrWhiteSpace(resolved))
                {
                    address = resolved;
                }
            }
        }
        else
        {
            var geo = await _geocoding.GeocodeAsync(address, HttpContext.RequestAborted);
            if (geo != null)
            {
                latitude = geo.Latitude;
                longitude = geo.Longitude;
            }
        }

        // Kayıt, kategori çözümü, Operations bildirimi ve denetim kaydı API'de
        // — burada tekrarlanmaz.
        var result = await _faultApi.CreateGuestAsync(new CreateFaultRequest
        {
            Id = faultId,
            Category = vm.Category,
            Description = vm.Description,
            Address = address,
            ReporterName = vm.ContactName,
            ReporterPhone = normalizedPhone,
            Latitude = latitude,
            Longitude = longitude,
            PhotoUrls = photoResult.SavedUrls
        }, HttpContext.GetClientIp(), HttpContext.RequestAborted);

        if (!result.Success)
        {
            // Fotoğraflar API'den önce diske yazıldı; kayıt oluşmadığı için silinir.
            // 409'da klasör aynı kimlikli başka bir arızaya ait, yalnızca bu istekte yazılanlar silinir.
            if (result.Conflict)
            {
                await _photos.DeleteFilesAsync(faultId, photoResult.SavedUrls);
            }
            else
            {
                await _photos.DeleteFolderAsync(faultId);
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Arıza kaydedilemedi. Lütfen daha sonra tekrar deneyin.");
            return View(vm);
        }

        return RedirectToAction(nameof(ReportSubmitted), new { id = result.Id });
    }

    public IActionResult ReportSubmitted(string id)
    {
        ViewData["FaultId"] = id;
        return View();
    }

    [HttpGet]
    public IActionResult TrackReport()
    {
        return View();
    }

    // Arıza numarası ve telefonla yapılan otomatik takip denemelerini sınırlar.
    [EnableRateLimiting("guest-track")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TrackReport(string faultId, string phone, string countryCode = "")
    {
        // Telefon E.164'e normalize edilir; eski kayıtlarla eşleşebilmek için ham değerle birlikte aranır.
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(phone))
        {
            candidates.Add(phone.Trim());
            if (PhoneNumber.TryNormalize(countryCode, phone, out var e164, out _))
            {
                candidates.Add(e164);
            }
        }

        var result = candidates.Count == 0
            ? FaultLookupResult.NotFoundResult()
            : await _faultApi.TrackAsync(faultId, candidates, HttpContext.GetClientIp(), HttpContext.RequestAborted);

        if (result.NotFound)
        {
            ModelState.AddModelError(string.Empty, "Bu numara ve telefonla eşleşen bir kayıt bulunamadı.");
            return View();
        }

        if (result.Fault is not FaultApiModel fault)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Kayıt şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.");
            return View();
        }

        return View("TrackResult", fault);
    }
}