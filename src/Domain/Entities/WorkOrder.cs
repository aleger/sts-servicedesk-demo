namespace StsServiceDesk.Domain.Entities;

public sealed class WorkOrder
{
    public Guid Id { get; set; }

    public Guid SiteId { get; set; }

    public Site Site { get; set; } = null!;

    public Guid EquipmentId { get; set; }

    public Equipment Equipment { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public WorkOrderPriority Priority { get; set; }

    public WorkOrderStatus Status { get; set; }

    public Guid? AssignedTechnicianId { get; set; }

    public StaffMember? AssignedTechnician { get; set; }

    public DateTimeOffset? ScheduledFor { get; set; }

    public Guid CreatedByStaffId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
