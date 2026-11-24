namespace SmartFault.Api.Dtos;

// Operations Dashboard ve Reports sayfasının özet istatistik ihtiyacı.
public class FaultSummaryResponse
{
    public int Total { get; set; }
    public int Open { get; set; }
    public int Critical { get; set; }
    public int InProgress { get; set; }
    public int Resolved { get; set; }
}

// Günlük ve aylık arıza trendi sorgularının ortak şekli.
public class FaultTrendResponse
{
    public string[] Labels { get; set; } = Array.Empty<string>();
    public int[] Reported { get; set; } = Array.Empty<int>();
    public int[] Resolved { get; set; } = Array.Empty<int>();
}

// Kategoriye ve önceliğe göre arıza sayımı sorgularının ortak şekli.
public class FaultCountsResponse
{
    public string[] Labels { get; set; } = Array.Empty<string>();
    public int[] Counts { get; set; } = Array.Empty<int>();
}

public class TeamPerformanceRow
{
    public string Team { get; set; } = "";
    public int Completed { get; set; }
    public int Active { get; set; }
    public double? AvgRating { get; set; }
    public int RatedCount { get; set; }
}
