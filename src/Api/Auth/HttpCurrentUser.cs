using System.Security.Claims;
using StsServiceDesk.Application.Abstractions;
using StsServiceDesk.Domain;

namespace StsServiceDesk.Api.Auth;

/// <summary>
/// Reads the JWT claims for this request. Claims are read when a property is used,
/// not in the constructor, so an anonymous action such as the demo login can still
/// construct the controller that happens to depend on this type.
/// </summary>
public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public Guid Id => Guid.Parse(Required("sub"));

    public string Email => Principal.FindFirstValue("email") ?? string.Empty;

    public string DisplayName => Principal.FindFirstValue("name") ?? string.Empty;

    public UserRole Role => Enum.Parse<UserRole>(Required("role"));

    public bool IsInRole(UserRole role) => Role == role;

    private ClaimsPrincipal Principal =>
        _accessor.HttpContext?.User
        ?? throw new InvalidOperationException("Current user was resolved outside an HTTP request.");

    private string Required(string claimType) =>
        Principal.FindFirstValue(claimType)
        ?? throw new InvalidOperationException($"Token is missing {claimType}.");
}
