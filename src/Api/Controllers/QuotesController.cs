using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StsServiceDesk.Api.Auth;
using StsServiceDesk.Application.Common;
using StsServiceDesk.Application.Quotes;

namespace StsServiceDesk.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Policy = Policies.CoordinatorOrManager)]
[Route("api/v{version:apiVersion}/quotes")]
public sealed class QuotesController : ControllerBase
{
    private readonly IQuoteService _quotes;

    public QuotesController(IQuoteService quotes)
    {
        _quotes = quotes;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<QuoteSummary>>> List(
        [FromQuery] QuoteListQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _quotes.ListAsync(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<QuoteDetail>> Get(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _quotes.GetAsync(id, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<QuoteDetail>> Create(CreateQuoteRequest request, CancellationToken cancellationToken)
    {
        var created = await _quotes.CreateAsync(request, cancellationToken);
        return Created($"/api/v1/quotes/{created.Id}", created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<QuoteDetail>> Update(
        Guid id,
        UpdateQuoteRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _quotes.UpdateDraftAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = Policies.ManagerOnly)]
    public async Task<ActionResult<QuoteDetail>> Approve(
        Guid id,
        RowVersionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _quotes.ApproveAsync(id, request.RowVersion, cancellationToken));
    }

    [HttpPost("{id:guid}/send")]
    [Authorize(Policy = Policies.ManagerOnly)]
    public async Task<ActionResult<QuoteDetail>> Send(
        Guid id,
        RowVersionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _quotes.SendAsync(id, request.RowVersion, cancellationToken));
    }

    [HttpPost("{id:guid}/accept")]
    [Authorize(Policy = Policies.ManagerOnly)]
    public async Task<ActionResult<QuoteDetail>> Accept(
        Guid id,
        RowVersionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _quotes.AcceptAsync(id, request.RowVersion, cancellationToken));
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = Policies.ManagerOnly)]
    public async Task<ActionResult<QuoteDetail>> Reject(
        Guid id,
        RowVersionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _quotes.RejectAsync(id, request.RowVersion, cancellationToken));
    }
}
