namespace StsServiceDesk.Domain.WorkOrders;

/// <summary>
/// The legal edges of the work-order state machine.
/// Open -> Scheduled -> InProgress -> Completed, and Cancelled from any active state.
/// Completed and Cancelled are terminal. Scheduling still requires an assigned technician;
/// that rule lives in the application service because it needs the row, not just the status.
/// </summary>
public static class WorkOrderWorkflow
{
    private static readonly IReadOnlyDictionary<WorkOrderStatus, WorkOrderStatus[]> Allowed =
        new Dictionary<WorkOrderStatus, WorkOrderStatus[]>
        {
            [WorkOrderStatus.Open] = [WorkOrderStatus.Scheduled, WorkOrderStatus.Cancelled],
            [WorkOrderStatus.Scheduled] = [WorkOrderStatus.InProgress, WorkOrderStatus.Cancelled],
            [WorkOrderStatus.InProgress] = [WorkOrderStatus.Completed, WorkOrderStatus.Cancelled],
            [WorkOrderStatus.Completed] = [],
            [WorkOrderStatus.Cancelled] = [],
        };

    public static bool CanTransition(WorkOrderStatus from, WorkOrderStatus to) =>
        Allowed.TryGetValue(from, out var next) && next.Contains(to);

    public static IReadOnlyList<WorkOrderStatus> Next(WorkOrderStatus from) =>
        Allowed.TryGetValue(from, out var next) ? next : [];
}
