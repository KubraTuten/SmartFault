using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;
using SmartFault.Api.Extensions;

namespace SmartFault.Api.Services;

public class WorkOrderAssignmentService : IWorkOrderAssignmentService
{
    private readonly SmartFaultDbContext _context;
    private readonly IEmployeeWorkloadService _workload;

    public WorkOrderAssignmentService(SmartFaultDbContext context, IEmployeeWorkloadService workload)
    {
        _context = context;
        _workload = workload;
    }

    public async Task SetInitialPrimaryAsync(WorkOrder workOrder, Employee employee, bool saveChanges = true, CancellationToken ct = default)
    {
        _context.WorkOrderAssignments.Add(new WorkOrderAssignment
        {
            WorkOrderId = workOrder.Id,
            Team = employee.Team?.Name ?? "",
            EmployeeId = employee.Id,
            Role = AssignmentRole.Primary,
            AssignedOn = DateTime.Now
        });

        if (saveChanges)
        {
            await _context.SaveChangesAsync(ct);
        }
    }

    public async Task<AssignmentChangeResult> TransferPrimaryAsync(string workOrderId, int newEmployeeId, string? note, CancellationToken ct = default)
    {
        var workOrder = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == workOrderId, ct);
        if (workOrder == null)
        {
            return AssignmentChangeResult.Fail("Work order not found.");
        }

        if (IsClosed(workOrder.Status))
        {
            return AssignmentChangeResult.Fail($"Work order {workOrder.Id} is closed — it can no longer be transferred.");
        }

        var employee = await _context.Employees
            .Include(e => e.Team)
            .FirstOrDefaultAsync(e => e.Id == newEmployeeId, ct);
        if (employee == null)
        {
            return AssignmentChangeResult.Fail("Selected employee was not found.");
        }

        var newTeam = employee.Team?.Name ?? "";

        var currentPrimary = await _context.WorkOrderAssignments
            .FirstOrDefaultAsync(a => a.WorkOrderId == workOrderId
                                   && a.Role == AssignmentRole.Primary
                                   && a.EndedOn == null, ct);

        if (currentPrimary != null && currentPrimary.Team == newTeam && currentPrimary.EmployeeId == newEmployeeId)
        {
            return AssignmentChangeResult.Fail($"{employee.Name} already owns this work order.");
        }

        // Devralan ekip destek olarak çalışıyorsa aynı ekip için iki aktif satır oluşmasın diye kapatılır.
        var existingSupport = await _context.WorkOrderAssignments
            .FirstOrDefaultAsync(a => a.WorkOrderId == workOrderId
                                   && a.Team == newTeam
                                   && a.Role == AssignmentRole.Supporting
                                   && a.EndedOn == null, ct);
        if (existingSupport != null)
        {
            existingSupport.EndedOn = DateTime.Now;
            existingSupport.EndReason = AssignmentEndReason.Transferred;
            existingSupport.EndNote = "Promoted to primary team.";
        }

        var previousEmployeeId = currentPrimary?.EmployeeId ?? workOrder.EmployeeId;

        if (currentPrimary != null)
        {
            currentPrimary.EndedOn = DateTime.Now;
            currentPrimary.EndReason = AssignmentEndReason.Transferred;
            currentPrimary.EndNote = string.IsNullOrWhiteSpace(note)
                ? $"Transferred to {newTeam}."
                : note.Trim();
        }

        _context.WorkOrderAssignments.Add(new WorkOrderAssignment
        {
            WorkOrderId = workOrderId,
            Team = newTeam,
            EmployeeId = employee.Id,
            Role = AssignmentRole.Primary,
            AssignedOn = DateTime.Now
        });

        // "Şu anki Primary" yansıması.
        workOrder.Team = newTeam;
        workOrder.EmployeeId = employee.Id;

        // Devirden sonra iş yeniden kabul edilmeli; bekleme/red durumları da temizlenir.
        workOrder.Status = WorkOrderStatus.Assigned;
        workOrder.AcceptedOn = null;
        ClearHold(workOrder);

        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == workOrder.FaultId, ct);
        if (fault != null)
        {
            fault.AssignedTeam = newTeam;
            fault.Status = workOrder.Status.ToFaultStatus();
        }

        // Önce kaydet: RecalculateAsync SQL'e çevrildiği için DB'deki eski EmployeeId'yi görür.
        // Sıra değişirse iş yükü sayıları yanlış personelin üzerinde kalır.
        await _context.SaveChangesAsync(ct);

        await _workload.RecalculateAsync(previousEmployeeId, ct);
        await _workload.RecalculateAsync(employee.Id, ct);

        await _context.SaveChangesAsync(ct);

        return AssignmentChangeResult.Ok($"{workOrder.Id} transferred to {newTeam} ({employee.Name}). The new team must accept it.");
    }

    public async Task<AssignmentChangeResult> AddSupportingAsync(string workOrderId, int employeeId, CancellationToken ct = default)
    {
        var workOrder = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == workOrderId, ct);
        if (workOrder == null)
        {
            return AssignmentChangeResult.Fail("Work order not found.");
        }

        if (IsClosed(workOrder.Status))
        {
            return AssignmentChangeResult.Fail($"Work order {workOrder.Id} is closed — no supporting team can be added.");
        }

        var employee = await _context.Employees
            .Include(e => e.Team)
            .FirstOrDefaultAsync(e => e.Id == employeeId, ct);
        if (employee == null)
        {
            return AssignmentChangeResult.Fail("Selected employee was not found.");
        }

        var team = employee.Team?.Name ?? "";

        // Zaten aktif bir görevi (Primary ya da Supporting) olan ekip tekrar eklenmez.
        var alreadyActive = await _context.WorkOrderAssignments
            .AnyAsync(a => a.WorkOrderId == workOrderId && a.Team == team && a.EndedOn == null, ct);
        if (alreadyActive)
        {
            return AssignmentChangeResult.Fail($"{team} is already working on {workOrder.Id}.");
        }

        _context.WorkOrderAssignments.Add(new WorkOrderAssignment
        {
            WorkOrderId = workOrderId,
            Team = team,
            EmployeeId = employee.Id,
            Role = AssignmentRole.Supporting,
            AssignedOn = DateTime.Now
        });

        // Destek eklemek işin sahibini değiştirmez.
        await _workload.RecalculateAsync(employee.Id, ct);

        await _context.SaveChangesAsync(ct);

        return AssignmentChangeResult.Ok($"{team} added as a supporting team on {workOrder.Id}.");
    }

    public async Task<AssignmentChangeResult> RemoveSupportingAsync(int assignmentId, CancellationToken ct = default)
    {
        var assignment = await _context.WorkOrderAssignments
            .FirstOrDefaultAsync(a => a.Id == assignmentId, ct);

        if (assignment == null || assignment.EndedOn != null)
        {
            return AssignmentChangeResult.Fail("That assignment is already closed.");
        }

        // Primary atama buradan kapatılamaz — aksi halde iş emri sahipsiz kalırdı.
        if (assignment.Role == AssignmentRole.Primary)
        {
            return AssignmentChangeResult.Fail(
                "The primary team cannot simply be removed — transfer the work order to another team instead.");
        }

        assignment.EndedOn = DateTime.Now;
        assignment.EndReason = AssignmentEndReason.Removed;
        assignment.EndNote = "Removed by Operations.";

        await _workload.RecalculateAsync(assignment.EmployeeId, ct);

        await _context.SaveChangesAsync(ct);

        return AssignmentChangeResult.Ok($"{assignment.Team} removed from {assignment.WorkOrderId}.");
    }

    public async Task<int> EndAllActiveAsync(string workOrderId, AssignmentEndReason reason, string? note,
        bool saveChanges = true, CancellationToken ct = default)
    {
        var open = await _context.WorkOrderAssignments
            .Where(a => a.WorkOrderId == workOrderId && a.EndedOn == null)
            .ToListAsync(ct);

        if (open.Count == 0)
        {
            return 0;
        }

        var now = DateTime.Now;
        foreach (var assignment in open)
        {
            assignment.EndedOn = now;
            assignment.EndReason = reason;
            assignment.EndNote = note;
            await _workload.RecalculateAsync(assignment.EmployeeId, ct);
        }

        if (saveChanges)
        {
            await _context.SaveChangesAsync(ct);
        }

        return open.Count;
    }

    public async Task<AssignmentRole?> ActiveRoleForTeamAsync(string workOrderId, string team, CancellationToken ct = default)
    {
        var assignment = await _context.WorkOrderAssignments
            .FirstOrDefaultAsync(a => a.WorkOrderId == workOrderId && a.Team == team && a.EndedOn == null, ct);

        return assignment?.Role;
    }

    // Kapanmış iş emri: üzerinde artık görevlendirme değişikliği yapılamaz.
    private static bool IsClosed(WorkOrderStatus status)
        => status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled or WorkOrderStatus.Rejected;

    private static void ClearHold(WorkOrder workOrder)
    {
        workOrder.HoldReason = null;
        workOrder.HoldNote = null;
        workOrder.OnHoldSince = null;
        workOrder.PreHoldStatus = null;
    }
}
