namespace StsServiceDesk.Application.Exceptions;

/// <summary>The caller is authenticated but asked for a row that does not exist. Mapped to HTTP 404.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}

/// <summary>
/// The row exists, but the requested change fights its current state
/// (illegal transition, or a stale rowversion). Mapped to HTTP 409.
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

/// <summary>The caller is authenticated, but this role or assignment does not allow the action. Mapped to HTTP 403.</summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }
}

/// <summary>Email or password was not recognized. Mapped to HTTP 401. The message does not say which one failed.</summary>
public sealed class UnauthorizedAppException : Exception
{
    public UnauthorizedAppException(string message) : base(message)
    {
    }
}

/// <summary>The body was well-formed JSON but broke a business input rule the attributes did not cover. Mapped to HTTP 400.</summary>
public sealed class AppValidationException : Exception
{
    public AppValidationException(string message) : base(message)
    {
    }
}
