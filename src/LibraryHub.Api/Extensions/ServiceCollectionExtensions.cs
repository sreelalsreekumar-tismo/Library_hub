using System.Diagnostics;
using LibraryHub.Api.ExceptionHandling;
using LibraryHub.Application.Abstractions;
using LibraryHub.Infrastructure.Catalog;
using LibraryHub.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LibraryHub.Api.Extensions;

// DAY 1 - AddLibraryServices (TimeProvider = singleton: stateless shared clock). DAY 4 - ProblemDetails + traceId, health checks (self = live, DB = ready), typed catalogue client with resilience.
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLibraryServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        return services;
    }

    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
        {
            ctx.ProblemDetails.Extensions["traceId"] =
                Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;
        });
        services.AddExceptionHandler<GlobalExceptionHandler>();
        return services;
    }

    public static IServiceCollection AddLibraryHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
            .AddDbContextCheck<LibraryDbContext>("database", tags: ["ready"]);
        return services;
    }

    public static IServiceCollection AddBookCatalog(this IServiceCollection services, IConfiguration config)
    {
        var baseUrl = config["BookCatalog:BaseUrl"] ?? throw new InvalidOperationException("BookCatalog:BaseUrl missing.");
        if (!baseUrl.EndsWith('/')) baseUrl += "/";

        services.AddHttpClient<IBookCatalogClient, BookCatalogClient>(c => c.BaseAddress = new Uri(baseUrl))
            .AddStandardResilienceHandler(o =>
            {
                // DAY 4 stretch - retry is safe here because GET is idempotent; retrying a POST that creates something could create it twice.
                o.Retry.MaxRetryAttempts = 2;
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
                // Circuit breaker sampling window must be >= 2x attempt timeout
                o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
            });
        return services;
    }
}
