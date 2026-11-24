using SmartFault.Api.Entities;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Services;

// Ekip görevlendirmelerinin tek yetkili yeri; WorkOrder.Team/EmployeeId yalnızca buradan yazılır.
public interface IWorkOrderAssignmentService
{
    // İlk Primary atamayı açar; satırı yalnızca ekler, kaydetmeyi çağırana bırakır.
    Task SetInitialPrimaryAsync(WorkOrder workOrder, Employee employee, bool saveChanges = true, CancellationToken ct = default);

    // Devir: mevcut Primary kapanır, yenisi açılır, iş emri yeniden Assigned'a döner.
    // Destek ekipleri bu işlemden etkilenmez.
    Task<AssignmentChangeResult> TransferPrimaryAsync(string workOrderId, int newEmployeeId, string? note, CancellationToken ct = default);

    // Destek ekip ekler; Primary, WorkOrder.Team ve durum değişmez.
    Task<AssignmentChangeResult> AddSupportingAsync(string workOrderId, int employeeId, CancellationToken ct = default);

    // Destek atamasını kapatır; Primary bu yolla kapatılamaz, sahibi TransferPrimary değiştirir.
    Task<AssignmentChangeResult> RemoveSupportingAsync(int assignmentId, CancellationToken ct = default);

    // İş emri kapanınca açık kalan tüm atamaları damgalar; geçmiş kaydı silinmez.
    Task<int> EndAllActiveAsync(string workOrderId, AssignmentEndReason reason, string? note, bool saveChanges = true, CancellationToken ct = default);

    /* Verilen ekibin bu iş emrindeki AKTİF rolü; yoksa null. */
    Task<AssignmentRole?> ActiveRoleForTeamAsync(string workOrderId, string team, CancellationToken ct = default);
}

// Servis sonucunun çağırana anlaşılır dönüşü.
public record AssignmentChangeResult(bool Success, string Message)
{
    public static AssignmentChangeResult Ok(string message) => new(true, message);
    public static AssignmentChangeResult Fail(string message) => new(false, message);
}
