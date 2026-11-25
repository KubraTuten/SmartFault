using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Helpers;

namespace SmartFault.Api.Controllers;

// Operations ve Customer'ın ortak profil ucu; Field'ınki api/field/profile'da
// çünkü o Employee'yi düzenler.
[Authorize]
[ApiController]
[Route("api/profile")]
public class ProfileController : ControllerBase
{
    private readonly SmartFaultDbContext _context;

    public ProfileController(SmartFaultDbContext context)
    {
        _context = context;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        if (CurrentUserId is not int userId)
        {
            return Unauthorized();
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return NotFound();
        }

        return Ok(new MyProfileResponse
        {
            Name = user.Name,
            Email = user.Email,
            Phone = user.Phone,
            LastActive = user.LastActive
        });
    }

    [HttpPut]
    public async Task<IActionResult> Edit(EditProfileRequest request)
    {
        if (CurrentUserId is not int userId)
        {
            return Unauthorized();
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return NotFound();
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

        user.Name = name;
        user.Phone = phone;

        await _context.SaveChangesAsync();

        return Ok();
    }
}
