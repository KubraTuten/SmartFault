using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;
using SmartFault.Api.Helpers;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Field kontrol paneli: personelin kendi kaydı ve panel için dar bir görev listesi.
[Authorize(Roles = "Field")]
[ApiController]
[Route("api/field")]
public class FieldController : ControllerBase
{
    private readonly SmartFaultDbContext _context;
    private readonly IEmployeeWorkloadService _workload;

    public FieldController(SmartFaultDbContext context, IEmployeeWorkloadService workload)
    {
        _context = context;
        _workload = workload;
    }

    // JWT'deki EmployeeId claim'i üzerinden oturumdaki personel kaydı.
    private async Task<Employee?> CurrentEmployeeAsync()
    {
        if (!int.TryParse(User.FindFirst("EmployeeId")?.Value, out var employeeId))
        {
            return null;
        }

        return await _context.Employees
            .Include(e => e.Team)
            .FirstOrDefaultAsync(e => e.Id == employeeId);
    }

    // Panel: personel özeti + birincil ekibin görevleri (destek atamaları hariç).
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var teamName = employee.Team?.Name ?? "";

        var tasks = await _context.WorkOrders
            .Where(w => w.Team == teamName)
            .ToListAsync();

        return Ok(new FieldDashboardResponse
        {
            EmployeeName = employee.Name,
            Team = teamName,
            Status = employee.Status.ToString(),
            Tasks = tasks.Select(w => new FieldDashboardTaskItem
            {
                Id = w.Id,
                Location = w.Location,
                DueOn = w.DueOn,
                Priority = w.Priority.ToString(),
                Status = w.Status.ToString()
            }).ToList()
        });
    }

    // Offline'dan dönüşte iş yükü yeniden hesaplanır.
    [HttpPost("toggle-availability")]
    public async Task<IActionResult> ToggleAvailability()
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        if (employee.Status == EmployeeStatus.Offline)
        {
            var activeOrders = await _workload.RecalculateAsync(employee.Id);
            employee.Status = activeOrders > 0 ? EmployeeStatus.OnTask : EmployeeStatus.Available;
        }
        else
        {
            employee.Status = EmployeeStatus.Offline;
        }

        await _context.SaveChangesAsync();

        return Ok();
    }

    // Ekibe atanmış arızalar (harita) — durum filtresi yok, Resolved da dahil.
    [HttpGet("map")]
    public async Task<IActionResult> Map()
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var teamName = employee.Team?.Name ?? "";

        var faults = await _context.Faults
            .Include(f => f.Category)
            .Where(f => f.AssignedTeam == teamName)
            .ToListAsync();

        return Ok(new FieldMapResponse
        {
            TeamName = teamName,
            Faults = faults.Select(FaultsController.ToSummary).ToList()
        });
    }

    [HttpGet("profile")]
    public async Task<IActionResult> Profile()
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        return Ok(new FieldProfileResponse
        {
            Name = employee.Name,
            RoleTitle = employee.RoleTitle,
            Team = employee.Team?.Name,
            Status = employee.Status.ToString(),
            Phone = employee.Phone,
            ActiveOrders = employee.ActiveOrders,
            CompletedOrders = employee.CompletedOrders
        });
    }

    // Bağlı bir login hesabı varsa ad/telefon orada da güncellenir.
    [HttpPut("profile")]
    public async Task<IActionResult> EditProfile(EditFieldProfileRequest request)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Phone))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Ad ve telefon zorunludur." });
        }

        var name = request.Name.Trim();

        if (name.Length > InputLimits.Name || request.Phone.Length > InputLimits.Phone)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bir veya daha fazla alan çok uzun." });
        }

        if (!PhoneNumber.TryNormalize(null, request.Phone, out var phone, out var phoneError))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = phoneError });
        }

        employee.Name = name;
        employee.Phone = phone;

        var linkedUser = await _context.Users.FirstOrDefaultAsync(u => u.EmployeeId == employee.Id);
        if (linkedUser != null)
        {
            linkedUser.Name = name;
            linkedUser.Phone = phone;
        }

        await _context.SaveChangesAsync();

        return Ok();
    }
}
