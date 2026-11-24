using SmartFault.Web.Models;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Services;

namespace SmartFault.Web.Tests.Services;

/* OutageService.Classify is a pure function of (outage, now) — no DB access,
   so the service is constructed directly without a database. */
public class OutageClassifyTests
{
    private static OutageBucket Classify(PlannedOutage o, DateTime now)
        => new OutageService().Classify(o, now);

    private static PlannedOutage Window(DateTime start, DateTime end, OutageStatus status = OutageStatus.Scheduled)
        => new() { Id = "O1", StartsOn = start, EndsOn = end, Status = status };

    private static readonly DateTime Now = new(2026, 6, 15, 12, 0, 0);

    [Fact]
    public void Cancelled_status_wins_even_inside_the_active_window()
        => Assert.Equal(OutageBucket.Cancelled,
            Classify(Window(Now.AddHours(-1), Now.AddHours(1), OutageStatus.Cancelled), Now));

    [Fact]
    public void Completed_status_wins_even_before_the_window_starts()
        => Assert.Equal(OutageBucket.Completed,
            Classify(Window(Now.AddHours(1), Now.AddHours(2), OutageStatus.Completed), Now));

    [Fact]
    public void Before_the_window_is_Upcoming()
        => Assert.Equal(OutageBucket.Upcoming,
            Classify(Window(Now.AddHours(1), Now.AddHours(3)), Now));

    [Fact]
    public void Inside_the_window_is_Active()
        => Assert.Equal(OutageBucket.Active,
            Classify(Window(Now.AddHours(-1), Now.AddHours(1)), Now));

    [Fact]
    public void After_the_window_is_Completed_even_if_status_still_says_Scheduled()
        => Assert.Equal(OutageBucket.Completed,
            Classify(Window(Now.AddHours(-3), Now.AddHours(-1)), Now));

    [Fact]
    public void Window_boundaries_are_inclusive()
    {
        Assert.Equal(OutageBucket.Active, Classify(Window(Now, Now.AddHours(1)), Now));       // starts exactly now
        Assert.Equal(OutageBucket.Active, Classify(Window(Now.AddHours(-1), Now), Now));      // ends exactly now
    }

    [Fact]
    public void InProgress_status_still_defers_to_the_calendar_window()
        => Assert.Equal(OutageBucket.Upcoming,
            Classify(Window(Now.AddHours(2), Now.AddHours(4), OutageStatus.InProgress), Now));
}
