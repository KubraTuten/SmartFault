using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Models.ViewModels.Operations;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

// Global arama API üzerinden; salt okunur.
[Area("Operations")]
[Authorize(Roles = "Operations")]
public class SearchController : Controller
{
    private readonly ISearchApi _searchApi;

    public SearchController(ISearchApi searchApi)
    {
        _searchApi = searchApi;
    }

    // Index: Arama metnine göre arıza, iş emri, personel ve ekipleri listeler.
    public async Task<IActionResult> Index(string? q)
    {
        var term = q?.Trim() ?? "";
        var vm = new SearchResultsVm { Query = term };

        ViewData["Query"] = q;

        // Arama metni yoksa API'ye hiç istek gönderilmeden boş sonuç döner.
        if (term.Length == 0)
        {
            return View(vm);
        }

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["SearchError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(vm);
        }

        var result = await _searchApi.SearchAsync(token, term, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["SearchError"] = "Arama şu anda yapılamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(vm);
        }

        vm.Faults = result.Faults;
        vm.WorkOrders = result.WorkOrders;
        vm.Employees = result.Employees;
        vm.Teams = result.Teams;

        return View(vm);
    }
}
