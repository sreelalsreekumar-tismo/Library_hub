using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryHub.Application.Common.Behaviors;

// DAY 4 - cross-cutting concern written once instead of in every handler. Uses message templates (not string interpolation) so logs stay structured and searchable.
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var name = typeof(TRequest).Name;
        logger.LogInformation("Handling {RequestName}", name);
        var sw = Stopwatch.StartNew();
        var response = await next(ct);
        logger.LogInformation("Handled {RequestName} in {ElapsedMs} ms", name, sw.ElapsedMilliseconds);
        return response;
    }
}
