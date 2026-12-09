using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StsServiceDesk.Application.Abstractions;
using StsServiceDesk.Application.Common;
using StsServiceDesk.Application.Exceptions;
using StsServiceDesk.Domain.WorkOrders;

namespace StsServiceDesk.Application.WorkOrders;

public sealed class WorkOrderService : IWorkOrderService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly TimeProvider _clock;
    private readonly ILogger<WorkOrderService> _logger;

    public WorkOrderService(
        IAppDbContext db,
        ICurrentUser current,
        TimeProvider clock,
        ILogger<WorkOrderService> logger)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PagedResult<WorkOrderSummary>> ListAsync(WorkOrderListQuery query, CancellationToken cancellationToken)
    {
        EnsurePage(query.Page, query.PageSize);

        var filtered = _db.WorkOrders.AsNoTracking().AsQueryable();
        if (_current.Role == UserRole.Technician)
        {
            filtered = filtered.Where(order => order.AssignedTechnicianId == _current.Id);
        }

        if (query.SiteId is Guid siteId)
        {
            filtered = filtered.Where(order => order.SiteId == siteId);
        }

        if (query.Status is WorkOrderStatus status)
        {
            filtered = filtered.Where(order => order.Status == status);
        }

        var total = await filtered.CountAsync(cancellationToken);
        var items = await filtered
            .OrderByDescending(order => order.Priority)
            .ThenByDescending(order => order.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(order => new WorkOrderSummary(
                order.Id,
                order.Title,
                order.Status,
                order.Priority,
                order.SiteId,
                order.Site.Name,
                order.Site.City,
                order.Site.State,
                order.Equipment.Model,
                order.AssignedTechnicianId,
                order.AssignedTechnician != null ? order.AssignedTechnician.DisplayName : null,
                order.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<WorkOrderSummary>(items, query.Page, query.PageSize, total);
    }

    public async Task<WorkOrderDetail> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        // Allowed transitions are computed in memory. Putting that call inside Select
        // would ask SQL Server to run a C# method.
        var row = await _db.WorkOrders
            .AsNoTracking()
            .Where(order => order.Id == id)
            .Select(order => new
            {
                order.Id,
                order.Title,
                order.Notes,
                order.Status,
                order.Priority,
                order.SiteId,
                SiteName = order.Site.Name,
                order.EquipmentId,
                EquipmentType = order.Equipment.Type,
                EquipmentManufacturer = order.Equipment.Manufacturer,
                EquipmentModel = order.Equipment.Model,
                order.AssignedTechnicianId,
                TechnicianName = order.AssignedTechnician != null ? order.AssignedTechnician.DisplayName : null,
                order.ScheduledFor,
                order.CreatedAt,
                order.UpdatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            throw new NotFoundException("Work order was not found.");
        }

        EnsureVisible(row.AssignedTechnicianId);
        return new WorkOrderDetail(
            row.Id,
            row.Title,
            row.Notes,
            row.Status,
            row.Priority,
            row.SiteId,
            row.SiteName,
            row.EquipmentId,
            row.EquipmentType,
            row.EquipmentManufacturer,
            row.EquipmentModel,
            row.AssignedTechnicianId,
            row.TechnicianName,
            row.ScheduledFor,
            row.CreatedAt,
            row.UpdatedAt,
            WorkOrderWorkflow.Next(row.Status));
    }

    public async Task<WorkOrderDetail> CreateAsync(CreateWorkOrderRequest request, CancellationToken cancellationToken)
    {
        var siteExists = await _db.Sites.AsNoTracking().AnyAsync(site => site.Id == request.SiteId, cancellationToken);
        if (!siteExists)
        {
            throw new NotFoundException("Site was not found.");
        }

        var equipment = await _db.Equipment
            .AsNoTracking()
            .Where(item => item.Id == request.EquipmentId)
            .Select(item => new { item.Id, item.SiteId })
            .FirstOrDefaultAsync(cancellationToken);
        if (equipment is null)
        {
            throw new NotFoundException("Equipment was not found.");
        }

        if (equipment.SiteId != request.SiteId)
        {
            throw new AppValidationException("That equipment is not installed at the selected site.");
        }

        var now = _clock.GetUtcNow();
        var workOrder = new WorkOrder
        {
            Id = Guid.NewGuid(),
            SiteId = request.SiteId,
            EquipmentId = request.EquipmentId,
            Title = request.Title.Trim(),
            Notes = Clean(request.Notes),
            Priority = request.Priority,
            Status = WorkOrderStatus.Open,
            CreatedByStaffId = _current.Id,
            CreatedAt = now,
            UpdatedAt = now,
        };

        _db.WorkOrders.Add(workOrder);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Work order {WorkOrderId} opened by {StaffId}", workOrder.Id, _current.Id);
        return await GetAsync(workOrder.Id, cancellationToken);
    }

    public async Task<WorkOrderDetail> AssignAsync(Guid id, AssignWorkOrderRequest request, CancellationToken cancellationToken)
    {
        var workOrder = await TrackedAsync(id, cancellationToken);
        var technician = await _db.StaffMembers
            .AsNoTracking()
            .Where(member => member.Id == request.TechnicianId)
            .Select(member => new { member.Id, member.Role })
            .FirstOrDefaultAsync(cancellationToken);
        if (technician is null || technician.Role != UserRole.Technician)
        {
            throw new AppValidationException("Choose a technician.");
        }

        workOrder.AssignedTechnicianId = technician.Id;
        workOrder.ScheduledFor = request.ScheduledFor;
        workOrder.UpdatedAt = _clock.GetUtcNow();
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Work order {WorkOrderId} assigned to {TechnicianId} by {StaffId}",
            workOrder.Id,
            technician.Id,
            _current.Id);
        return await GetAsync(workOrder.Id, cancellationToken);
    }

    public async Task<WorkOrderDetail> TransitionAsync(Guid id, TransitionWorkOrderRequest request, CancellationToken cancellationToken)
    {
        var workOrder = await TrackedAsync(id, cancellationToken);

        // Work-order edges are a pure function of two statuses. Quote edges are methods on the
        // entity, because the next spec adds a precondition inside Quote.Approve.
        if (!WorkOrderWorkflow.CanTransition(workOrder.Status, request.Status))
        {
            throw new ConflictException($"Cannot move a work order from {workOrder.Status} to {request.Status}.");
        }

        if (request.Status == WorkOrderStatus.Cancelled && _current.Role == UserRole.Technician)
        {
            throw new ForbiddenException("Technicians cannot cancel a work order. Ask a coordinator.");
        }

        if (request.Status == WorkOrderStatus.Scheduled && workOrder.AssignedTechnicianId is null)
        {
            throw new ConflictException("Assign a technician before scheduling the work order.");
        }

        var note = Clean(request.Note);
        if (note is not null)
        {
            workOrder.Notes = string.IsNullOrWhiteSpace(workOrder.Notes)
                ? note
                : workOrder.Notes + Environment.NewLine + note;
        }

        var from = workOrder.Status;
        workOrder.Status = request.Status;
        workOrder.UpdatedAt = _clock.GetUtcNow();
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Work order {WorkOrderId} moved from {FromStatus} to {ToStatus} by {StaffId}",
            workOrder.Id,
            from,
            request.Status,
            _current.Id);
        return await GetAsync(workOrder.Id, cancellationToken);
    }

    private async Task<WorkOrder> TrackedAsync(Guid id, CancellationToken cancellationToken)
    {
        var workOrder = await _db.WorkOrders.FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
        if (workOrder is null)
        {
            throw new NotFoundException("Work order was not found.");
        }

        EnsureVisible(workOrder.AssignedTechnicianId);
        return workOrder;
    }

    private void EnsureVisible(Guid? assignedTechnicianId)
    {
        if (_current.Role == UserRole.Technician && assignedTechnicianId != _current.Id)
        {
            throw new ForbiddenException("This work order is assigned to someone else.");
        }
    }

    private static void EnsurePage(int page, int pageSize)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            throw new AppValidationException("Page must be at least 1 and page size must be between 1 and 100.");
        }
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
