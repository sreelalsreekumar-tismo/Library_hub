using Serilog.Context;

namespace LibraryHub.Api.Middleware;

// DAY 2 (R6) - gives every request an id: reuse the caller's X-Correlation-Id (so a trace can span several services) or create one.
// Written to TraceIdentifier (shown in ProblemDetails), the response header and Serilog LogContext (so every log line of the request has it).
public class CorrelationIdMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault()
                            ?? Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Response.Headers["X-Correlation-Id"] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}

public static class CorrelationIdExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
        => app.UseMiddleware<CorrelationIdMiddleware>();
}   