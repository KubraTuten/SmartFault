using SmartFault.Api.Data;
using SmartFault.Api.Entities;

namespace SmartFault.Api.Services;

public class AuditService : IAuditService
{
    private readonly SmartFaultDbContext _context;

    public AuditService(SmartFaultDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(int? userId, string action, string module, string ipAddress, bool success = true)
    {
        _context.Logs.Add(new LogEntry
        {
            Timestamp = DateTime.Now,
            UserId = userId,
            Action = action,
            Module = module,
            IpAddress = ipAddress,
            Success = success
        });

        await _context.SaveChangesAsync();
    }
}
