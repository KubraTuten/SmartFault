using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Data;

namespace SmartFault.Api.Controllers;

// Arıza kategorileri — salt okuma. Hassas alan yok, entity doğrudan dönüyor.
[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly SmartFaultDbContext _context;

    public CategoriesController(SmartFaultDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var categories = await _context.Categories
            .Where(c => c.Active)
            .OrderBy(c => c.Name)
            .ToListAsync();

        // Boş liste de geçerli bir cevaptır, 404 döndürülmez.
        return Ok(categories);
    }
}
