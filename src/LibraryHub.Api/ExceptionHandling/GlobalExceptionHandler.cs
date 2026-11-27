using FluentValidation;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.ExceptionHandling;

// DAY 4 - ONE place that turns exceptions into HTTP answers (RFC 9457 ProblemDetails). Replaces the Day 2/3 try/catch middleware.
// The 500 branch logs the real exception but sends only a generic message, so internals (messages, stack traces) are never leaked to clients.
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        ProblemDetails problem;
        switch (exception)
        {
            case ValidationException ve:
                problem = new HttpValidationProblemDetails(
                    ve.Errors.GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray()))
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed"
                };
                break;
            case LibraryRuleException lre:
                problem = Create(StatusCodes.Status400BadRequest, "Business rule violated", lre.Message);
                break;
            case UnauthorizedException ue:
                problem = Create(StatusCodes.Status401Unauthorized, "Unauthorized", ue.Message);
                break;
            case NotFoundException nf:
                problem = Create(StatusCodes.Status404NotFound, "Not found", nf.Message);
                break;
            case ConflictException ce:
                problem = Create(StatusCodes.Status409Conflict, "Conflict", ce.Message);
                break;
            default:
                logger.LogError(exception, "Unhandled exception for {Path}", httpContext.Request.Path);
                problem = Create(StatusCodes.Status500InternalServerError, "Server error",
                    "An unexpected error occurred.");
                break;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static ProblemDetails Create(int status, string title, string detail)
        => new() { Status = status, Title = title, Detail = detail };
}
