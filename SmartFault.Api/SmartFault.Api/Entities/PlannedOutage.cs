using SmartFault.Api.Enums;

namespace SmartFault.Api.Entities;

// Planlı elektrik kesintisi; arızadan ayrı bir kavram. Şemayı bu proje oluşturmuyor.
public class PlannedOutage
{
    public string Id { get; set; } = "";

    public string Area { get; set; } = "";

    public DateTime StartsOn { get; set; }
    public DateTime EndsOn { get; set; }

    public string PublicDescription { get; set; } = "";

    // Yalnızca Operations'ın gördüğü not; müşteriye giden DTO'lara konmamalı.
    public string? InternalNote { get; set; }

    public OutageStatus Status { get; set; } = OutageStatus.Scheduled;

    public DateTime? CancelledOn { get; set; }
    public string? CancellationReason { get; set; }

    public DateTime CreatedOn { get; set; }
    public int? CreatedByUserId { get; set; }

    // Operations'ın kesinti listesi aktif+geçmiş atamaları gösterir.
    public List<OutageAssignment> Assignments { get; set; } = new();
}
