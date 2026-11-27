using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LibraryHub.Api.Filters;

// DAY 2 - action filter (not middleware) because it needs MVC information: the controller action name. Middleware only knows the URL path.
public class ActionTimingFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var sw = Stopwatch.StartNew();
        await next();
        sw.Stop();

        var action = context.ActionDescriptor.RouteValues["action"] ?? "unknown";
        context.HttpContext.RequestServices
            .GetRequiredService<ILogger<ActionTimingFilter>>()
            .LogInformation("Action {Action} completed in {ElapsedMs} ms", action, sw.ElapsedMilliseconds);
    }
}       