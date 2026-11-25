using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// Liste ve detay aynı şekli kullanır; Status/Priority Web'in enum'ları olarak taşınır.
public class FaultApiModel
{
    public string Id { get; set; } = "";
    public DateTime ReportedOn { get; set; }

    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }

    public string Description { get; set; } = "";
    public string Address { get; set; } = "";

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Priority Priority { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public FaultStatus Status { get; set; }

    public string AssignedTeam { get; set; } = "Unassigned";

    public string ReporterName { get; set; } = "";
    public string ReporterPhone { get; set; } = "";

    public int? Rating { get; set; }
    public string? RatingComment { get; set; }

    public List<FaultPhotoApiModel> Photos { get; set; } = new();
    public AiAnalysisApiModel? Ai { get; set; }

    // Yalnızca GetById doldurur. Operations Details HasActiveWorkOrder'ı,
    // Customer Details HoldReason/HoldSince'i okur.
    public bool HasActiveWorkOrder { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderHoldReason? HoldReason { get; set; }
    public DateTime? HoldSince { get; set; }
}

public class FaultPhotoApiModel
{
    public int Id { get; set; }
    public string Url { get; set; } = "";
    public DateTime UploadedOn { get; set; }

    // "Reporter" (bildirenden) veya "Field" (sahadan).
    public string Source { get; set; } = "";
}

public class AiAnalysisApiModel
{
    public string PredictedCategory { get; set; } = "";
    public int Confidence { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Priority SuggestedPriority { get; set; }

    public List<AiAlternativeApiModel> Alternatives { get; set; } = new();
    public bool Accepted { get; set; }
}

public class AiAlternativeApiModel
{
    public string Label { get; set; } = "";
    public int Percent { get; set; }
}

// GetForOperationsAsync'in dış zarfı — PagedOutagesApiModel ile aynı desen.
public class PagedFaultsApiModel
{
    public List<FaultApiModel> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
}
