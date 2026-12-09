using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StsServiceDesk.Api.Auth;
using StsServiceDesk.Application.Staff;

namespace StsServiceDesk.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Policy = Policies.CoordinatorOrManager)]
[Route("api/v{version:apiVersion}/staff")]
public sealed class StaffController : ControllerBase
{
    private readonly IStaffService _staff;

    public StaffController(IStaffService staff)
    {
        _staff = staff;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StaffSummary>>> List(CancellationToken cancellationToken)
    {
        return Ok(await _staff.ListAsync(cancellationToken));
    }
}
