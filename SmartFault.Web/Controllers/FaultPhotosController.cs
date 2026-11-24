using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Helpers;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Controllers;

// Fotoğraf baytları bu sunucunun diskinde; erişim kararını API verir, burası dosyayı servis eder.
[Authorize]
public class FaultPhotosController : Controller
{
    private readonly IFaultApi _faultApi;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<FaultPhotosController> _logger;

    public FaultPhotosController(IFaultApi faultApi, IWebHostEnvironment env, ILogger<FaultPhotosController> logger)
    {
        _faultApi = faultApi;
        _env = env;
        _logger = logger;
    }

    public async Task<IActionResult> Get(int id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return NotFound();
        }

        var access = await _faultApi.GetPhotoAccessAsync(token, id, HttpContext.RequestAborted);
        if (access == null)
        {
            return NotFound();
        }

        var path = FaultPhotoStorage.PhysicalPathFor(_env.ContentRootPath, access.FaultId, access.Url);
        var contentType = path == null ? null : FaultPhotoStorage.ContentTypeFor(path);

        if (path == null || contentType == null || !System.IO.File.Exists(path))
        {
            // Veritabanında kayıt olup dosya bulunamazsa uyarı loglanır.
            _logger.LogWarning("Fault photo {PhotoId} for fault {FaultId} is recorded but missing on disk.",
                id, access.FaultId);
            return NotFound();
        }

        // Fotoğrafın başka kullanıcılar arasında cache üzerinden paylaşılmasını engeller.
        Response.Headers.CacheControl = "private, max-age=3600";

        return PhysicalFile(path, contentType);
    }
}
