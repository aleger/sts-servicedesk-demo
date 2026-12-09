using System.ComponentModel.DataAnnotations;
using StsServiceDesk.Application.Common;

namespace StsServiceDesk.Application.WorkOrders;

public sealed class WorkOrderListQuery
{
    public Guid? SiteId { get; set; }

    public WorkOrderStatus? Status { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}

public sealed class CreateWorkOrderRequest
{
    [Required]
    public Guid SiteId { get; set; }

    [Required]
    public Guid EquipmentId { get; set; }

    [Required]
    [MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Notes { get; set; }

    [Required]
    [EnumDataType(typeof(WorkOrderPriority))]
    public WorkOrderPriority Priority { get; set; }
}

public sealed class AssignWorkOrderRequest
{
    [Required]
    public Guid TechnicianId { get; set; }

    public DateTimeOffset? ScheduledFor { get; set; }
}

public sealed class TransitionWorkOrderRequest
{
    [Required]
    [EnumDataType(typeof(WorkOrderStatus))]
    public WorkOrderStatus Status { get; set; }

    [MaxLength(4000)]
    public string? Note { get; set; }
}

public sealed record WorkOrderSummary(
    Guid Id,
    string Title,
    WorkOrderStatus Status,
    WorkOrderPriority Priority,
    Guid SiteId,
    string SiteName,
    string City,
    string State,
    string EquipmentModel,
    Guid? TechnicianId,
    string? TechnicianName,
    DateTimeOffset UpdatedAt);

public sealed record WorkOrderDetail(
    Guid Id,
    string Title,
    string? Notes,
    WorkOrderStatus Status,
    WorkOrderPriority Priority,
    Guid SiteId,
    string SiteName,
    Guid EquipmentId,
    EquipmentType EquipmentType,
    string EquipmentManufacturer,
    string EquipmentModel,
    Guid? TechnicianId,
    string? TechnicianName,
    DateTimeOffset? ScheduledFor,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<WorkOrderStatus> AllowedTransitions);

public interface IWorkOrderService
{
    Task<PagedResult<WorkOrderSummary>> ListAsync(WorkOrderListQuery query, CancellationToken cancellationToken);

    Task<WorkOrderDetail> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<WorkOrderDetail> CreateAsync(CreateWorkOrderRequest request, CancellationToken cancellationToken);

    Task<WorkOrderDetail> AssignAsync(Guid id, AssignWorkOrderRequest request, CancellationToken cancellationToken);

    Task<WorkOrderDetail> TransitionAsync(Guid id, TransitionWorkOrderRequest request, CancellationToken cancellationToken);
}
