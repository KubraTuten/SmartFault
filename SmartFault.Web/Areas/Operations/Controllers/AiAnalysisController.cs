using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

// Operations'ın kendi arıza listesiyle aynı uç (GetForOperationsAsync),
// yalnızca sayfalama yok — tüm arızalar tek seferde.
[Area("Operations")]
[Authorize(Roles = "Operations")]
public class AiAnalysisController : Controller
{
    private readonly IFaultApi _faultApi;

    public AiAnalysisController(IFaultApi faultApi)
    {
        _faultApi = faultApi;
    }

    public async Task<IActionResult> Index(string? id)
    {
        ViewData["Selected"] = id;

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<FaultApiModel>());
        }

        var all = new List<FaultApiModel>();
        var page = 1;
        while (true)
        {
            var paged = await _faultApi.GetForOperationsAsync(token, null, null, null, page, HttpContext.RequestAborted);
            if (paged is null)
            {
                TempData["FaultError"] = "Arıza listesi şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
                return View(new List<FaultApiModel>());
            }

            all.AddRange(paged.Items);
            if (page >= paged.TotalPages)
            {
                break;
            }
            page++;
        }

        return View(all);
    }
}
