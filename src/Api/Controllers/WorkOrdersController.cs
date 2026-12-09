using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StsServiceDesk.Api.Auth;
using StsServiceDesk.Application.Common;
using StsServiceDesk.Application.WorkOrders;

namespace StsServiceDesk.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/work-orders")]
public sealed class WorkOrdersController : ControllerBase
{
    private readonly IWorkOrderService _workOrders;

    public WorkOrdersController(IWorkOrderService workOrders)
    {
        _workOrders = workOrders;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<WorkOrderSummary>>> List(
        [FromQuery] WorkOrderListQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _workOrders.ListAsync(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkOrderDetail>> Get(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _workOrders.GetAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = Policies.CoordinatorOrManager)]
    public async Task<ActionResult<WorkOrderDetail>> Create(
        CreateWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _workOrders.CreateAsync(request, cancellationToken);
        return Created($"/api/v1/work-orders/{created.Id}", created);
    }

    [HttpPost("{id:guid}/assignment")]
    [Authorize(Policy = Policies.CoordinatorOrManager)]
    public async Task<ActionResult<WorkOrderDetail>> Assign(
        Guid id,
        AssignWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _workOrders.AssignAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:guid}/transitions")]
    public async Task<ActionResult<WorkOrderDetail>> Transition(
        Guid id,
        TransitionWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _workOrders.TransitionAsync(id, request, cancellationToken));
    }
}
