using StsServiceDesk.Domain;
using StsServiceDesk.Domain.WorkOrders;

namespace StsServiceDesk.Api.UnitTests;

public sealed class WorkOrderWorkflowTests
{
    [Theory]
    [InlineData(WorkOrderStatus.Open, WorkOrderStatus.Scheduled, true)]
    [InlineData(WorkOrderStatus.Open, WorkOrderStatus.Cancelled, true)]
    [InlineData(WorkOrderStatus.Open, WorkOrderStatus.Completed, false)]
    [InlineData(WorkOrderStatus.Scheduled, WorkOrderStatus.InProgress, true)]
    [InlineData(WorkOrderStatus.InProgress, WorkOrderStatus.Completed, true)]
    [InlineData(WorkOrderStatus.InProgress, WorkOrderStatus.Cancelled, true)]
    [InlineData(WorkOrderStatus.Completed, WorkOrderStatus.Open, false)]
    [InlineData(WorkOrderStatus.Cancelled, WorkOrderStatus.Open, false)]
    public void Transitions_match_the_board_rules(WorkOrderStatus from, WorkOrderStatus to, bool allowed)
    {
        Assert.Equal(allowed, WorkOrderWorkflow.CanTransition(from, to));
    }

    [Fact]
    public void Open_work_offers_schedule_or_cancel()
    {
        var next = WorkOrderWorkflow.Next(WorkOrderStatus.Open);

        Assert.Contains(WorkOrderStatus.Scheduled, next);
        Assert.Contains(WorkOrderStatus.Cancelled, next);
        Assert.DoesNotContain(WorkOrderStatus.Completed, next);
    }
}
