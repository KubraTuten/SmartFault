using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Controllers;

// Yalnızca erişim kararı verir; fotoğraf baytları Web'in diskinde kalır.
[Authorize]
[ApiController]
[Route("api/faultphotos")]
public class FaultPhotosController : ControllerBase
{
    private readonly SmartFaultDbContext _context;

    public FaultPhotosController(SmartFaultDbContext context)
    {
        _context = context;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    // Bulunamama ile yetkisizlik arasında fark gösterilmez, ikisi de 404.
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        var photo = await _context.FaultPhotos.FirstOrDefaultAsync(p => p.Id == id);
        if (photo == null)
        {
            return NotFound();
        }

        if (!await CanViewAsync(photo.FaultId))
        {
            return NotFound();
        }

        return Ok(new FaultPhotoAccess { FaultId = photo.FaultId, Url = photo.Url });
    }

    private async Task<bool> CanViewAsync(string faultId)
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;

        if (roleClaim == Role.Operations.ToString())
        {
            return true;
        }

        if (roleClaim == Role.Field.ToString())
        {
            if (!int.TryParse(User.FindFirst("EmployeeId")?.Value, out var employeeId))
            {
                return false;
            }

            // Field yalnızca kendi ekibine ait iş emirlerinin fotoğraflarını görebilir.
            var teamName = await _context.Employees
                .Where(e => e.Id == employeeId)
                .Select(e => e.Team!.Name)
                .FirstOrDefaultAsync();

            if (string.IsNullOrEmpty(teamName))
            {
                return false;
            }

            return await _context.WorkOrders.AnyAsync(w => w.FaultId == faultId && w.Team == teamName);
        }

        if (roleClaim == Role.Customer.ToString())
        {
            if (CurrentUserId is not int userId)
            {
                return false;
            }

            // Customer yalnızca kendi bildirdiği arızaların fotoğraflarını görebilir.
            return await _context.Faults.AnyAsync(f => f.Id == faultId && f.UserId == userId);
        }

        return false;
    }
}
