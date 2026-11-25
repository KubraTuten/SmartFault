namespace SmartFault.Api.Dtos;

// Bir arıza; liste ve tekil kayıt aynı şekli kullanır, Customer'dan gizlenecek alan yok.
public class FaultSummary
{
    public string Id { get; set; } = "";
    public DateTime ReportedOn { get; set; }

    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }

    public string Description { get; set; } = "";
    public string Address { get; set; } = "";

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public string Priority { get; set; } = "";
    public string Status { get; set; } = "";

    public string AssignedTeam { get; set; } = "Unassigned";

    public string ReporterName { get; set; } = "";
    public string ReporterPhone { get; set; } = "";

    public int? Rating { get; set; }
    public string? RatingComment { get; set; }

    public List<FaultPhotoSummary> Photos { get; set; } = new();
    public AiAnalysisSummary? Ai { get; set; }

    // Yalnızca GetById doldurur; liste uçlarında her satır için iki ek WorkOrder sorgusu olurdu.
    public bool HasActiveWorkOrder { get; set; }
    public string? HoldReason { get; set; }
    public DateTime? HoldSince { get; set; }
}

public class FaultPhotoSummary
{
    public int Id { get; set; }
    public string Url { get; set; } = "";
    public DateTime UploadedOn { get; set; }

    // "Reporter" veya "Field".
    public string Source { get; set; } = "";
}

public class AiAnalysisSummary
{
    public string PredictedCategory { get; set; } = "";
    public int Confidence { get; set; }
    public string SuggestedPriority { get; set; } = "";
    public List<AiAlternativeSummary> Alternatives { get; set; } = new();
    public bool Accepted { get; set; }
}

public class AiAlternativeSummary
{
    public string Label { get; set; } = "";
    public int Percent { get; set; }
}

// GetForOperations dış zarfı — sayfalama bilgisi ve liste birlikte.
public class PagedFaults
{
    public List<FaultSummary> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
}
