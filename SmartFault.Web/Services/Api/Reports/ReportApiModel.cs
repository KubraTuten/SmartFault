namespace SmartFault.Web.Services.Api;

// Operations Dashboard ve Reports sayfasının özet istatistikleri.
public class FaultSummaryApiModel
{
    public int Total { get; set; }
    public int Open { get; set; }
    public int Critical { get; set; }
    public int InProgress { get; set; }
    public int Resolved { get; set; }
}

// GetTrendByDayAsync ve GetTrendByMonthAsync'in ortak şekli.
public class FaultTrendApiModel
{
    public string[] Labels { get; set; } = Array.Empty<string>();
    public int[] Reported { get; set; } = Array.Empty<int>();
    public int[] Resolved { get; set; } = Array.Empty<int>();
}

// GetCountsByCategoryAsync ve GetCountsByPriorityAsync'in ortak şekli.
public class FaultCountsApiModel
{
    public string[] Labels { get; set; } = Array.Empty<string>();
    public int[] Counts { get; set; } = Array.Empty<int>();
}

public class TeamPerformanceApiModel
{
    public string Team { get; set; } = "";
    public int Completed { get; set; }
    public int Active { get; set; }
    public double? AvgRating { get; set; }
    public int RatedCount { get; set; }
}
