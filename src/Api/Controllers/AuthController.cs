using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StsServiceDesk.Application.Abstractions;
using StsServiceDesk.Application.Auth;

namespace StsServiceDesk.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IDemoAuthService _auth;
    private readonly ICurrentUser _current;

    public AuthController(IDemoAuthService auth, ICurrentUser current)
    {
        _auth = auth;
        _current = current;
    }

    /// <summary>
    /// DEMO ONLY. Checks one of the three seeded fictional users and returns a JWT.
    /// The React app and Scalar use this to sign in. Do not copy it into a customer system.
    /// </summary>
    [HttpPost("demo-token")]
    [AllowAnonymous]
    public async Task<ActionResult<DemoLoginResult>> DemoToken(DemoLoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _auth.SignInAsync(request.Email, request.Password, cancellationToken);
        return Ok(result);
    }

    [HttpGet("/api/v{version:apiVersion}/me")]
    [Authorize]
    public ActionResult<CurrentUserDto> Me()
    {
        return Ok(new CurrentUserDto(_current.Id, _current.Email, _current.DisplayName, _current.Role));
    }
}
