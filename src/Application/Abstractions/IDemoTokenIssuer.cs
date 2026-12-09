namespace StsServiceDesk.Application.Abstractions;

public sealed record StaffProfile(Guid Id, string Email, string DisplayName, UserRole Role);

public sealed record DemoToken(string AccessToken, DateTimeOffset ExpiresAt);

/// <summary>
/// Creates a signed JWT. Transient: it keeps no per-request state, and its dependencies
/// (options and the clock) are singletons, so a new instance per resolution cannot capture a DbContext.
/// </summary>
public interface IDemoTokenIssuer
{
    DemoToken Issue(StaffProfile staff);
}
