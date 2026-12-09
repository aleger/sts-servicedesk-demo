using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StsServiceDesk.Application.Sites;

namespace StsServiceDesk.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/sites")]
public sealed class SitesController : ControllerBase
{
    private readonly ISiteService _sites;

    public SitesController(ISiteService sites)
    {
        _sites = sites;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SiteSummary>>> List(CancellationToken cancellationToken)
    {
        return Ok(await _sites.ListAsync(cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SiteSummary>> Get(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _sites.GetAsync(id, cancellationToken));
    }

    [HttpGet("{id:guid}/equipment")]
    public async Task<ActionResult<IReadOnlyList<EquipmentSummary>>> Equipment(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _sites.ListEquipmentAsync(id, cancellationToken));
    }
}
