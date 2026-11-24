using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Data;
using SmartFault.Api.Enums;
using SmartFault.Api.Extensions;

namespace SmartFault.Api.Services;

public class EmployeeWorkloadService : IEmployeeWorkloadService
{
    private readonly SmartFaultDbContext _context;

    public EmployeeWorkloadService(SmartFaultDbContext context)
    {
        _context = context;
    }

    public async Task<int> RecalculateAsync(int? employeeId, CancellationToken ct = default)
    {
        if (employeeId is not int id)
        {
            return 0;
        }

        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (employee == null)
        {
            return 0;
        }

        var orders = await _context.WorkOrders.Where(w => w.EmployeeId == id).ToListAsync(ct);

        // "Açık iş" tanımı tek yerde: WorkOrderStatusExtensions.IsOpen.
        employee.ActiveOrders = orders.Count(w => w.Status.IsOpen());
        employee.CompletedOrders = orders.Count(w => w.Status == WorkOrderStatus.Completed);

        // Elle Offline'a geçmiş personelin durumu asla otomatik değiştirilmez.
        if (employee.Status != EmployeeStatus.Offline)
        {
            employee.Status = employee.ActiveOrders > 0 ? EmployeeStatus.OnTask : EmployeeStatus.Available;
        }

        // SaveChangesAsync bilerek yok; kaydetmeyi çağıran yapar.
        return employee.ActiveOrders;
    }
}
