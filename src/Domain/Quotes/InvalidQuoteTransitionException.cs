namespace StsServiceDesk.Domain.Quotes;

/// <summary>
/// The quote refused a status change. The API maps this to HTTP 409 ProblemDetails.
/// The domain type does not mention HTTP; the host decides the status code.
/// </summary>
public sealed class InvalidQuoteTransitionException : Exception
{
    public InvalidQuoteTransitionException(string message) : base(message)
    {
    }
}
