using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Enums;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Yalnızca erişim kararı verir; fotoğraf baytları Web'in diskinde kalır.
[Authorize]
[ApiController]
[Route("api/faultphotos")]
public class FaultPhotosController : ControllerBase
{
    private readonly SmartFaultDbContext _context;
    private readonly IWorkOrderAssignmentService _assignments;

    public FaultPhotosController(SmartFaultDbContext context, IWorkOrderAssignmentService assignments)
    {
        _context = context;
        _assignments = assignments;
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

            // Field, arızanın bir iş emrinde ana ekip ya da aktif destek ekibiyse fotoğrafları görür.
            // Kural FieldWorkOrdersController.WorkOrderForCurrentTeamAsync ile aynıdır.
            var teamName = await _context.Employees
                .Where(e => e.Id == employeeId)
                .Select(e => e.Team!.Name)
                .FirstOrDefaultAsync();

            if (string.IsNullOrEmpty(teamName))
            {
                return false;
            }

            var workOrders = await _context.WorkOrders
                .Where(w => w.FaultId == faultId)
                .Select(w => new { w.Id, w.Team })
                .ToListAsync();

            foreach (var wo in workOrders)
            {
                if (wo.Team == teamName || await _assignments.ActiveRoleForTeamAsync(wo.Id, teamName) is not null)
                {
                    return true;
                }
            }

            return false;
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
