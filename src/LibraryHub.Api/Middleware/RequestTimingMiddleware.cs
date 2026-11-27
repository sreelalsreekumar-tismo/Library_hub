using System.Diagnostics;

namespace LibraryHub.Api.Middleware;

// DAY 1 - measures how long the request took and returns it as X-Elapsed-Ms.
// The header is set in Response.OnStarting because headers cannot be changed after the response body has started; code after "await next" would be too late.
public class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;

    public RequestTimingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, TimeProvider timeProvider)
    {
        var stopwatch = Stopwatch.StartNew();
        context.Response.OnStarting(() =>
        {
            stopwatch.Stop();
            context.Response.Headers["X-Elapsed-Ms"] = ((long)stopwatch.Elapsed.TotalMilliseconds).ToString();
            return Task.CompletedTask;
        });
        await _next(context);
    }
}

public static class RequestTimingExtensions
{
    public static IApplicationBuilder UseRequestTiming(this IApplicationBuilder app)
        => app.UseMiddleware<RequestTimingMiddleware>();
}