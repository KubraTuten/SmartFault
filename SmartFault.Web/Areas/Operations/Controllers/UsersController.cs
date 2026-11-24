using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Extensions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

// Kullanıcı liste/Edit/ToggleActive/Delete API üzerinden. Create/ResetPassword/ResendInvitation
// burada: hepsi AccountController ile aynı token tablosunu paylaşan davet servisinden geçer.
[Area("Operations")]
[Authorize(Roles = "Operations")]
public class UsersController : Controller
{
    private readonly IUserApi _userApi;
    private readonly IEmployeeApi _employeeApi;
    private readonly IAccountInvitationService _invitations;

    public UsersController(IUserApi userApi, IEmployeeApi employeeApi, IAccountInvitationService invitations)
    {
        _userApi = userApi;
        _employeeApi = employeeApi;
        _invitations = invitations;
    }

    private string ClientIp => HttpContext.GetClientIp();
    private int? CurrentUserId => User.GetUserId();

    // Arama, rol ve aktiflik filtreli sayfalı liste — API üzerinden.
    public async Task<IActionResult> Index(string? q, Role? role, bool? active, int page = 1)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["UsersError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<UserListItemApiModel>());
        }

        var result = await _userApi.GetAllAsync(token, q, role, active, page, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["UsersError"] = "Kullanıcı listesi şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new List<UserListItemApiModel>());
        }

        ViewData["Query"] = q;
        ViewData["SelectedRole"] = role;
        ViewData["SelectedActive"] = active;

        // Login hesabı olmayan personel, Field kullanıcı eşleştirme kutusu için.
        var unlinked = await _employeeApi.GetUnlinkedAsync(token, HttpContext.RequestAborted);
        ViewBag.UnlinkedEmployees = unlinked ?? new List<UnlinkedEmployeeApiModel>();

        ViewData["TotalCount"] = result.TotalCount;
        ViewData["Page"] = result.Page;
        ViewData["TotalPages"] = result.TotalPages;

        return View(result.Items);
    }

    // Kullanıcı oluşturur ve Field rolünde seçilen Employee kaydıyla ilişkilendirir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string email, string phone, Role role, int? employeeId, string countryCode = "")
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
        {
            TempData["UsersError"] = "Ad ve e-posta zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            TempData["UsersError"] = "Telefon numarası zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        // Baştaki/sondaki boşluklar temizlenir (avatar baş-harf üretimini bozuyordu).
        name = name.Trim();

        if (name.Length > InputLimits.Name)
        {
            TempData["UsersError"] = $"Ad en fazla {InputLimits.Name} karakter olabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (!new EmailAddressAttribute().IsValid(email) || email.Length > InputLimits.Email)
        {
            TempData["UsersError"] = "Lütfen geçerli bir e-posta adresi girin.";
            return RedirectToAction(nameof(Index));
        }

        // Telefon E.164'e normalize edilir; geçersiz veya aşırı uzun değer reddedilir.
        if (!PhoneNumber.TryNormalize(countryCode, phone, out var normalizedPhone, out var phoneError))
        {
            TempData["UsersError"] = phoneError;
            return RedirectToAction(nameof(Index));
        }

        // Hesap pending olarak oluşturulur; kullanıcıya bir aktivasyon bağlantısı
        // e-postalanır ve kendi parolasını orada belirler. Düz parola üretilmez.
        var result = await _invitations.InviteAsync(
            name, email, normalizedPhone, role, employeeId, CurrentUserId, ClientIp);

        if (!result.Ok)
        {
            TempData["UsersError"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        TempData["InviteMessage"] = result.Message;
        if (result.ActivationLinkForDisplay is string link)
        {
            TempData["InviteLink"] = link;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string name, string email, Role role)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["UsersError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
        {
            TempData["UsersError"] = "Ad ve e-posta zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        // Baştaki/sondaki boşluklar temizlenir (avatar baş-harf üretimini bozuyordu).
        name = name.Trim();

        if (name.Length > InputLimits.Name)
        {
            TempData["UsersError"] = $"Ad en fazla {InputLimits.Name} karakter olabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (!new EmailAddressAttribute().IsValid(email) || email.Length > InputLimits.Email)
        {
            TempData["UsersError"] = "Lütfen geçerli bir e-posta adresi girin.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userApi.EditAsync(token, id, new EditUserRequest { Name = name, Email = email, Role = role }, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["UsersError"] = result.ErrorMessage ?? "Kullanıcı güncellenemedi. Lütfen tekrar deneyin.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Yönetici parola sıfırlama: tek kullanımlık bağlantı e-postalanır, düz parola üretilmez.
    // Hiç etkinleşmemiş hesapta bunun yerine davet yeniden gönderilir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id)
    {
        var result = await _invitations.SendPasswordResetAsync(id, CurrentUserId, ClientIp);

        TempData[result.Ok ? "InviteMessage" : "UsersError"] = result.Message;
        if (result.ActivationLinkForDisplay is string link)
        {
            TempData["InviteLink"] = link;
        }

        return RedirectToAction(nameof(Index));
    }

    // Yönetici pending bir hesaba aktivasyon davetini yeniden gönderir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendInvitation(int id)
    {
        var result = await _invitations.ResendActivationAsync(id, CurrentUserId, ClientIp);

        TempData[result.Ok ? "InviteMessage" : "UsersError"] = result.Message;
        if (result.ActivationLinkForDisplay is string link)
        {
            TempData["InviteLink"] = link;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["UsersError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userApi.ToggleActiveAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["UsersError"] = result.ErrorMessage ?? "Kullanıcı durumu değiştirilemedi. Lütfen tekrar deneyin.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["UsersError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userApi.DeleteAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["UsersError"] = result.ErrorMessage ?? "Kullanıcı silinemedi. Lütfen tekrar deneyin.";
        }

        return RedirectToAction(nameof(Index));
    }
}
