using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Shared;

namespace SmartFault.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error()
    {
        // Hata takibi için istek boyunca sabit kalan referans numarası oluşturulur.
        var referenceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        var handler = HttpContext.Features.Get<IExceptionHandlerFeature>();
        if (handler?.Error is not null)
        {
            // Hatanın ayrıntıları ve kullanıcıya verilen referans numarası loglanır.
            _logger.LogError(handler.Error,
                "Unhandled exception. ReferenceId={ReferenceId} Path={Path}",
                referenceId, handler.Path);
        }
        else
        {
            // Hata olmadan hata sayfasına erişildiğinde kayıt tutulur.
            _logger.LogWarning("Error page requested without an exception. ReferenceId={ReferenceId}", referenceId);
        }

        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View(BuildVm(referenceId, 500));
    }

    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult HttpStatus(int? code = null)
    {
        var statusCode = code ?? StatusCodes.Status404NotFound;
        var referenceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        // 5xx durumları uyarı, diğer durumlar bilgi seviyesinde loglanır.
        var originalPath = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath;
        if (statusCode >= 500)
        {
            _logger.LogWarning("Server error status {StatusCode} for {Path}. ReferenceId={ReferenceId}",
                statusCode, originalPath, referenceId);
        }
        else
        {
            _logger.LogInformation("Status {StatusCode} for {Path}.", statusCode, originalPath);
        }

        Response.StatusCode = statusCode;
        return View(BuildVm(referenceId, statusCode));
    }

    private ErrorVm BuildVm(string referenceId, int statusCode)
    {
        var vm = new ErrorVm { ReferenceId = referenceId, StatusCode = statusCode };

        // Giriş yapılmamışsa varsayılan Login adresi kullanılır.
        if (User.Identity?.IsAuthenticated != true)
        {
            return vm;
        }

        var area = User.IsInRole(nameof(Role.Operations)) ? nameof(Role.Operations)
            : User.IsInRole(nameof(Role.Customer)) ? nameof(Role.Customer)
            : User.IsInRole(nameof(Role.Field)) ? nameof(Role.Field)
            : null;

        if (area == null)
        {
            // Tanınmayan rol için güvenli varsayılan Login adresidir.
            return vm;
        }

        // Ana sayfa adresi oluşturulur; Url.Action başarısız olursa alternatif yol kullanılır.
        vm.HomeUrl = Url.Action("Index", "Home", new { area }) ?? $"/{area}/Home/Index";
        vm.HomeLabel = area switch
        {
            nameof(Role.Operations) => "Operasyon Portalına Dön",
            nameof(Role.Customer) => "Müşteri Portalına Dön",
            nameof(Role.Field) => "Saha Portalına Dön",
            _ => "Portala Dön"
        };
        return vm;
    }
}