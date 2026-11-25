using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Tests.Models;

/* Locks in the ordinal-ladder contract that today lives only as a comment in
   WorkOrderStatus.cs. AdvanceStatus relies on (int)Status + 1 and < Completed,
   so Created..Completed must stay 0..5 and Cancelled/OnHold/Rejected must stay
   strictly after Completed. Insert a value in the middle and these fail. */
public class EnumLadderTests
{
    [Fact]
    public void WorkOrderStatus_forward_ladder_is_0_to_5_in_order()
    {
        Assert.Equal(0, (int)WorkOrderStatus.Created);
        Assert.Equal(1, (int)WorkOrderStatus.Assigned);
        Assert.Equal(2, (int)WorkOrderStatus.Accepted);
        Assert.Equal(3, (int)WorkOrderStatus.TeamOnTheWay);
        Assert.Equal(4, (int)WorkOrderStatus.InProgress);
        Assert.Equal(5, (int)WorkOrderStatus.Completed);
    }

    [Theory]
    [InlineData(WorkOrderStatus.Cancelled)]
    [InlineData(WorkOrderStatus.OnHold)]
    [InlineData(WorkOrderStatus.Rejected)]
    public void Off_ladder_states_come_after_Completed(WorkOrderStatus s)
        => Assert.True((int)s > (int)WorkOrderStatus.Completed,
            $"{s} ({(int)s}) must be appended after Completed ({(int)WorkOrderStatus.Completed})");

    [Fact]
    public void Advancing_from_below_Completed_lands_on_the_next_forward_state()
    {
        // The exact arithmetic AdvanceStatus performs.
        for (var s = WorkOrderStatus.Created; s < WorkOrderStatus.Completed; s++)
        {
            var next = (WorkOrderStatus)((int)s + 1);
            Assert.True((int)next <= (int)WorkOrderStatus.Completed);
        }
    }

    [Fact]
    public void FaultStatus_ladder_is_stable()
    {
        Assert.Equal(0, (int)FaultStatus.Reported);
        Assert.Equal(1, (int)FaultStatus.Reviewed);
        Assert.Equal(2, (int)FaultStatus.Assigned);
        Assert.Equal(3, (int)FaultStatus.OnTheWay);
        Assert.Equal(4, (int)FaultStatus.InProgress);
        Assert.Equal(5, (int)FaultStatus.Resolved);
    }

    [Fact]
    public void AccountTokenPurpose_values_are_the_expected_three()
    {
        // DB'de metin olarak saklanır; API'deki kopyayla aynı adlar olmalı.
        Assert.Equal(new[] { "Activation", "PasswordReset", "EmailConfirmation" },
            Enum.GetNames<AccountTokenPurpose>());
    }
}
