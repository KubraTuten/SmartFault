using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Models;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Shared;
using System.Security.Claims;
using SmartFault.Web.Helpers;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize(Roles = "Customer")]
public class FaultsController : Controller
{
    private readonly IFaultPhotoService _photos;
    private readonly IGeocodingService _geocoding;
    private readonly ICategoryApi _categoryApi;
    private readonly IFaultApi _faultApi;

    public FaultsController(
        IFaultPhotoService photos, IGeocodingService geocoding, ICategoryApi categoryApi, IFaultApi faultApi)
    {
        _photos = photos;
        _geocoding = geocoding;
        _categoryApi = categoryApi;
        _faultApi = faultApi;
    }

    // Customer'ın kendi arızaları — SmartFault.Api üzerinden.
    public async Task<IActionResult> Index()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<FaultApiModel>());
        }

        var faults = await _faultApi.GetAllAsync(token, HttpContext.RequestAborted);
        if (faults is null)
        {
            TempData["FaultError"] = "Arıza kayıtlarınız şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new List<FaultApiModel>());
        }

        return View(faults);
    }

    // Arıza detayını göster. "Beklemede" bandı FaultApiModel'in bir alanı —
    // yalnızca GetById doldurur.
    public async Task<IActionResult> Details(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _faultApi.GetByIdAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (result.Fault is not FaultApiModel fault)
        {
            TempData["FaultError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        // "Beklemede" bandı, Fault.Status'e yeni bir değer eklemeden iş emrinden türetilir —
        // o alan zaman çizelgesinde, raporlarda ve filtrelerde sıra numarası olarak kullanılıyor.
        ViewData["HoldReason"] = fault.HoldReason;
        ViewData["HoldSince"] = fault.HoldSince;

        return View(fault);
    }

    // Report Fault sayfasını aç
    [HttpGet]
    public async Task<IActionResult> Report()
    {
        var vm = new ReportFaultVm
        {
            ContactName = User.Identity?.Name ?? "",
            ContactPhone = User.FindFirst(ClaimTypes.MobilePhone)?.Value ?? ""
        };

        // Kategoriler SmartFault.Api uzerinden geliyor (Guest formuyla ayni kaynak).
        var categories = await _categoryApi.GetAllAsync(HttpContext.RequestAborted);

        if (categories is null)
        {
            // Bu view'da model düzeyi hata özeti yok; mesaj Category alanına bağlanıyor.
            ModelState.AddModelError(nameof(ReportFaultVm.Category),
                "Kategori listesi su anda alinamadi. Lutfen birazdan tekrar deneyin.");
        }
        else
        {
            vm.Categories = categories.Select(c => c.Name).ToList();
        }

        return View(vm);
    }

    // Report Fault formu gönderildiğinde
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Report(ReportFaultVm vm)
    {
        var categories = await _categoryApi.GetAllAsync(HttpContext.RequestAborted);

        if (categories is null)
        {
            // Kategorisi çözülememiş arıza eksik veri demektir; kaydetmek yerine tekrar denenmesi istenir.
            ModelState.AddModelError(nameof(ReportFaultVm.Category),
                "Kategori listesi su anda alinamadi, bildiriminiz kaydedilemedi. Lutfen birazdan tekrar deneyin.");
            return View(vm);
        }

        vm.Categories = categories.Select(c => c.Name).ToList();

        // "Diğer" kategorisi seçilirse daha ayrıntılı açıklama istenir.
        if (vm.Category == FaultCategory.Other && vm.Description.Trim().Length < 20)
        {
            ModelState.AddModelError(nameof(vm.Description), $"\"{FaultCategory.Other}\" kategorisini seçtiğinizde arızayı daha ayrıntılı (en az bir cümle) açıklayın.");
        }

        // Telefon E.164'e normalize edilir; geçersiz veya aşırı uzun değer reddedilir.
        var normalizedPhone = "";
        if (!string.IsNullOrWhiteSpace(vm.ContactPhone)
            && !PhoneNumber.TryNormalize(vm.CountryCode, vm.ContactPhone, out normalizedPhone, out var phoneError))
        {
            ModelState.AddModelError(nameof(vm.ContactPhone), phoneError);
        }

        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            ModelState.AddModelError(string.Empty, "Oturum bilgisi eksik; lütfen yeniden giriş yapın.");
            return View(vm);
        }

        // Id burada, fotoğraf klasörü için, DB satırından önce üretilir —
        // Create isteği bu Id'yi taşır.
        var faultId = "FLT-" + Guid.NewGuid().ToString("N")[..8].ToUpper();

        // Bir dosya bile geçersizse (görsel değil / 5 MB üstü) hiçbiri kaydedilmez ve gerekçeler gösterilir.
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
        // Dış servis hatası bildirimi engellemez.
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

        // Kayıt, kategori çözümü, bildirim ve denetim kaydı API'de; ReporterName önceliği de orada.
        var result = await _faultApi.CreateAsync(token, new CreateFaultRequest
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
        }, HttpContext.RequestAborted);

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

        return RedirectToAction(nameof(Submitted), new { id = result.Id });
    }

    // Çözülmüş arıza için yıldız + opsiyonel yorum. Sahiplik ve kural kontrolleri API'de;
    // API'nin 400 yanıtı burada RatingError'a çevrilir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitRating(string id, int? rating, string? comment)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["RatingError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _faultApi.SubmitRatingAsync(token, id, new SubmitRatingRequest
        {
            Rating = rating,
            Comment = comment
        }, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["RatingError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["RatingSuccess"] = $"Teşekkürler — {id} için değerlendirmeniz kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    // Report başarılı olduktan sonra gösterilen sayfa
    public IActionResult Submitted(string id)
    {
        ViewData["FaultId"] = id;
        return View();
    }
}
