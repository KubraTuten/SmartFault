using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Extensions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Operations;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

// Personel + ekip CRUD'u API üzerinden. Opsiyonel login daveti bilerek burada:
// AccountController'ın kayıt/parola sıfırlama akışıyla aynı token tablosunu paylaşır.
[Area("Operations")]
[Authorize(Roles = "Operations")]
public class TeamsController : Controller
{
    private readonly IEmployeeApi _employeeApi;
    private readonly IAccountInvitationService _invitations;

    public TeamsController(IEmployeeApi employeeApi, IAccountInvitationService invitations)
    {
        _employeeApi = employeeApi;
        _invitations = invitations;
    }

    private string ClientIp => HttpContext.GetClientIp();
    private int? CurrentUserId => User.GetUserId();

    // Personel listesi, özet sayaçlar ve bağlı login e-postaları API üzerinden.
    public async Task<IActionResult> Index(int page = 1)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["TeamsError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<EmployeeListItemApiModel>());
        }

        var result = await _employeeApi.GetAllAsync(token, page, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["TeamsError"] = "Personel listesi şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new List<EmployeeListItemApiModel>());
        }

        ViewData["TotalCount"] = result.TotalCount;
        ViewData["TeamCount"] = result.TeamCount;
        ViewData["OnTaskCount"] = result.OnTaskCount;
        ViewData["AvailableCount"] = result.AvailableCount;
        ViewData["OfflineCount"] = result.OfflineCount;
        ViewData["ActiveOrdersSum"] = result.ActiveOrdersSum;

        ViewData["Page"] = result.Page;
        ViewData["TotalPages"] = result.TotalPages;

        return View(result.Items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateEmployeeVm form)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["TeamsError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(form.Name) || string.IsNullOrWhiteSpace(form.Team))
        {
            TempData["TeamsError"] = "Ad ve ekip zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        // Baştaki/sondaki boşluklar temizlenir (avatar baş-harf üretimini bozuyordu).
        form.Name = form.Name.Trim();
        form.Team = form.Team.Trim();

        if (string.IsNullOrWhiteSpace(form.Phone))
        {
            TempData["TeamsError"] = "Telefon numarası zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        if (form.Name.Length > InputLimits.Name
            || form.Team.Length > InputLimits.TeamName
            || form.RoleTitle.Length > InputLimits.RoleTitle)
        {
            TempData["TeamsError"] = "Bir veya daha fazla alan çok uzun.";
            return RedirectToAction(nameof(Index));
        }

        if (!string.IsNullOrWhiteSpace(form.Email)
            && (!new EmailAddressAttribute().IsValid(form.Email) || form.Email.Length > InputLimits.Email))
        {
            TempData["TeamsError"] = "Lütfen geçerli bir e-posta adresi girin.";
            return RedirectToAction(nameof(Index));
        }

        // Telefon E.164'e normalize edilir; geçersiz veya aşırı uzun değer reddedilir.
        if (!PhoneNumber.TryNormalize(form.CountryCode, form.Phone, out var normalizedPhone, out var phoneError))
        {
            TempData["TeamsError"] = phoneError;
            return RedirectToAction(nameof(Index));
        }

        var result = await _employeeApi.CreateAsync(token, new CreateEmployeeRequest
        {
            Name = form.Name,
            Team = form.Team,
            RoleTitle = form.RoleTitle,
            Phone = normalizedPhone
        }, HttpContext.RequestAborted);

        if (!result.Success || result.Id is not int employeeId)
        {
            TempData["TeamsError"] = result.ErrorMessage ?? "Personel kaydedilemedi. Lütfen tekrar deneyin.";
            return RedirectToAction(nameof(Index));
        }

        // E-posta verildiyse pending hesap + aktivasyon bağlantısı oluşturulur; düz parola üretilmez.
        if (!string.IsNullOrWhiteSpace(form.Email))
        {
            var inviteResult = await _invitations.InviteAsync(
                form.Name, form.Email, normalizedPhone, Role.Field, employeeId, CurrentUserId, ClientIp);

            if (!inviteResult.Ok)
            {
                TempData["TeamsError"] = inviteResult.AccountCreated
                    ? $"Personel kaydedildi. {inviteResult.Message}"
                    : $"Personel kaydedildi ama giriş hesabı oluşturulamadı — {inviteResult.Message}";
                return RedirectToAction(nameof(Index));
            }

            TempData["InviteMessage"] = inviteResult.Message;
            if (inviteResult.ActivationLinkForDisplay is string link)
            {
                TempData["InviteLink"] = link;
            }
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string name, string team, string roleTitle, string phone, EmployeeStatus status, string countryCode = "")
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["TeamsError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(team))
        {
            TempData["TeamsError"] = "Ad ve ekip zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            TempData["TeamsError"] = "Telefon numarası zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        // Baştaki/sondaki boşluklar temizlenir (avatar baş-harf üretimini bozuyordu).
        name = name.Trim();
        team = team.Trim();

        // roleTitle opsiyonel; bağlanmazsa boş kabul edilir (mevcut davranış korunur).
        roleTitle ??= "";

        if (name.Length > InputLimits.Name
            || team.Length > InputLimits.TeamName
            || roleTitle.Length > InputLimits.RoleTitle)
        {
            TempData["TeamsError"] = "Bir veya daha fazla alan çok uzun.";
            return RedirectToAction(nameof(Index));
        }

        // Telefon E.164'e normalize edilir; geçersiz veya aşırı uzun değer reddedilir.
        if (!PhoneNumber.TryNormalize(countryCode, phone, out var normalizedPhone, out var phoneError))
        {
            TempData["TeamsError"] = phoneError;
            return RedirectToAction(nameof(Index));
        }

        var result = await _employeeApi.EditAsync(token, id, new EditEmployeeRequest
        {
            Name = name,
            Team = team,
            RoleTitle = roleTitle,
            Phone = normalizedPhone,
            Status = status
        }, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["TeamsError"] = result.ErrorMessage ?? "Personel güncellenemedi. Lütfen tekrar deneyin.";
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
            TempData["TeamsError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _employeeApi.DeleteAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["TeamsError"] = result.ErrorMessage ?? "Personel kaldırılamadı. Lütfen tekrar deneyin.";
        }

        return RedirectToAction(nameof(Index));
    }
}
