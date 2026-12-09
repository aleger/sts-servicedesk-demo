using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using StsServiceDesk.Application.Exceptions;
using StsServiceDesk.Domain.Quotes;

namespace StsServiceDesk.Api.Exceptions;

/// <summary>
/// Turns a known domain or application exception into ProblemDetails.
/// Registered first in the pipeline so later middleware can throw and still get this shape.
/// </summary>
public sealed class ProblemExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<ProblemExceptionHandler> _logger;

    public ProblemExceptionHandler(IProblemDetailsService problemDetails, ILogger<ProblemExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, detail) = Map(exception);
        if (status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception. TraceId {TraceId}", httpContext.TraceIdentifier);
            detail = "An unexpected error occurred.";
        }
        else
        {
            _logger.LogWarning(
                "Request rejected with status {StatusCode}. TraceId {TraceId}. {Detail}",
                status,
                httpContext.TraceIdentifier,
                detail);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = TypeUrl(status),
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        httpContext.Response.StatusCode = status;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static (int Status, string Title, string Detail) Map(Exception exception) => exception switch
    {
        AppValidationException validation => (StatusCodes.Status400BadRequest, "Bad request", validation.Message),
        UnauthorizedAppException unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized", unauthorized.Message),
        ForbiddenException forbidden => (StatusCodes.Status403Forbidden, "Forbidden", forbidden.Message),
        NotFoundException missing => (StatusCodes.Status404NotFound, "Not found", missing.Message),
        ConflictException conflict => (StatusCodes.Status409Conflict, "Conflict", conflict.Message),
        InvalidQuoteTransitionException transition => (StatusCodes.Status409Conflict, "Conflict", transition.Message),
        DbUpdateConcurrencyException => (
            StatusCodes.Status409Conflict,
            "Conflict",
            "The quote was updated by someone else. Reload it and try again."),
        _ => (StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred."),
    };

    private static string TypeUrl(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        StatusCodes.Status401Unauthorized => "https://tools.ietf.org/html/rfc9110#section-15.5.2",
        StatusCodes.Status403Forbidden => "https://tools.ietf.org/html/rfc9110#section-15.5.4",
        StatusCodes.Status404NotFound => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        StatusCodes.Status409Conflict => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        _ => "https://tools.ietf.org/html/rfc9110#section-15.6.1",
    };
}
