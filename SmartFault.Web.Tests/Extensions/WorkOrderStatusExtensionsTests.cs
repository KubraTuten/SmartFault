using SmartFault.Web.Extensions;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Tests.Extensions;

public class WorkOrderStatusExtensionsTests
{
    [Theory]
    [InlineData(WorkOrderStatus.Created, FaultStatus.Assigned)]
    [InlineData(WorkOrderStatus.Assigned, FaultStatus.Assigned)]
    [InlineData(WorkOrderStatus.Accepted, FaultStatus.Assigned)]
    [InlineData(WorkOrderStatus.TeamOnTheWay, FaultStatus.OnTheWay)]
    [InlineData(WorkOrderStatus.InProgress, FaultStatus.InProgress)]
    [InlineData(WorkOrderStatus.Completed, FaultStatus.Resolved)]
    [InlineData(WorkOrderStatus.Rejected, FaultStatus.Reviewed)]
    [InlineData(WorkOrderStatus.Cancelled, FaultStatus.Assigned)]
    [InlineData(WorkOrderStatus.OnHold, FaultStatus.Assigned)]
    public void ToFaultStatus_maps_every_status(WorkOrderStatus wo, FaultStatus expected)
        => Assert.Equal(expected, wo.ToFaultStatus());

    [Fact]
    public void ToFaultStatus_covers_all_enum_values()
    {
        // Guards against a new WorkOrderStatus value slipping through the switch.
        foreach (var s in Enum.GetValues<WorkOrderStatus>())
        {
            var mapped = s.ToFaultStatus();
            Assert.True(Enum.IsDefined(mapped));
        }
    }

    [Theory]
    [InlineData(WorkOrderStatus.Created, true)]
    [InlineData(WorkOrderStatus.Assigned, true)]
    [InlineData(WorkOrderStatus.Accepted, true)]
    [InlineData(WorkOrderStatus.TeamOnTheWay, true)]
    [InlineData(WorkOrderStatus.InProgress, true)]
    [InlineData(WorkOrderStatus.OnHold, true)]   // deliberately still "open"
    [InlineData(WorkOrderStatus.Completed, false)]
    [InlineData(WorkOrderStatus.Cancelled, false)]
    [InlineData(WorkOrderStatus.Rejected, false)]
    public void IsOpen_membership(WorkOrderStatus s, bool expected)
        => Assert.Equal(expected, s.IsOpen());

    [Theory]
    [InlineData(WorkOrderStatus.Created, true)]
    [InlineData(WorkOrderStatus.OnHold, true)]
    [InlineData(WorkOrderStatus.Completed, true)]    // a completed WO still occupies its fault
    [InlineData(WorkOrderStatus.Cancelled, false)]
    [InlineData(WorkOrderStatus.Rejected, false)]
    public void OccupiesFault_membership(WorkOrderStatus s, bool expected)
        => Assert.Equal(expected, s.OccupiesFault());

    [Theory]
    [InlineData(WorkOrderStatus.Created, true)]
    [InlineData(WorkOrderStatus.Assigned, true)]
    [InlineData(WorkOrderStatus.Accepted, true)]
    [InlineData(WorkOrderStatus.TeamOnTheWay, true)]
    [InlineData(WorkOrderStatus.InProgress, true)]
    [InlineData(WorkOrderStatus.Completed, false)]
    [InlineData(WorkOrderStatus.OnHold, false)]
    [InlineData(WorkOrderStatus.Rejected, false)]
    [InlineData(WorkOrderStatus.Cancelled, false)]
    public void CanAdvance_membership(WorkOrderStatus s, bool expected)
        => Assert.Equal(expected, s.CanAdvance());

    [Fact]
    public void CanAdvance_implies_IsOpen()
    {
        foreach (var s in Enum.GetValues<WorkOrderStatus>())
        {
            if (s.CanAdvance())
            {
                Assert.True(s.IsOpen(), $"{s} can advance but is not open");
            }
        }
    }
}
