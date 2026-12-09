namespace StsServiceDesk.Application.Abstractions;

/// <summary>
/// Who the JWT says is calling. Scoped, because it is read from the current HTTP request.
/// A singleton must not depend on this: the request would be the first one that resolved it, forever.
/// </summary>
public interface ICurrentUser
{
    Guid Id { get; }

    string Email { get; }

    string DisplayName { get; }

    UserRole Role { get; }

    bool IsInRole(UserRole role);
}
