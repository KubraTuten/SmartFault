using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;

namespace SmartFault.Api.Controllers;

// Ekip listesi — Operations'ın "ekip ata" açılır kutusu için.
[Authorize(Roles = "Operations")]
[ApiController]
[Route("api/[controller]")]
public class TeamsController : ControllerBase
{
    private readonly SmartFaultDbContext _context;

    public TeamsController(SmartFaultDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var teams = await _context.Teams
            .OrderBy(t => t.Name)
            .Select(t => new TeamSummary { Id = t.Id, Name = t.Name })
            .ToListAsync();

        return Ok(teams);
    }
}
