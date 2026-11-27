using LibraryHub.Api.Extensions;
using LibraryHub.Api.Filters;
using LibraryHub.Api.Middleware;
using LibraryHub.Application;
using LibraryHub.Infrastructure.Extensions;
using LibraryHub.Api.Options;
using LibraryHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using Serilog;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// DAY 1 - Serilog: replaces the default logger so every log line goes to the console + rolling file. Sinks come from appsettings.json (ReadFrom.Configuration), so log output is changed without recompiling.
builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration));

// DAY 2 - Controllers + OpenAPI: controllers replaced the Day 1 minimal endpoints. ActionTimingFilter is registered globally so it runs for every action.
// JsonStringEnumConverter: enums are sent as "Premium" not 1, which is readable for API clients.
builder.Services.AddControllers(options =>
    options.Filters.Add<ActionTimingFilter>())
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

// DAY 1 - Options pattern: strongly-typed settings bound from the "LibrarySettings" section.
// ValidateOnStart = the app refuses to boot with bad config (e.g. LoanPeriodDays = 0) instead of failing later at runtime.
builder.Services.AddOptions<LibrarySettings>()
    .BindConfiguration(LibrarySettings.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// DAY 1/3/4 - one extension method per layer keeps Program.cs short (composition root).
// AddLibraryServices = Api level services; AddInfrastructure = EF Core + repositories (Day 3); AddApplication = MediatR + validators (Day 4);
// AddErrorHandling = ProblemDetails + GlobalExceptionHandler (Day 4); AddLibraryHealthChecks (Day 4); AddBookCatalog = typed HttpClient + resilience (Day 4 stretch).
builder.Services.AddLibraryServices();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddErrorHandling();
builder.Services.AddLibraryHealthChecks();
builder.Services.AddBookCatalog(builder.Configuration);
builder.Services.AddLibraryAuth();    // DAY 3 (R7/R8) - JWT bearer authentication + authorization policies

var app = builder.Build();

// DAY 1/2/4 - Middleware order (IMPORTANT): each one wraps everything that comes after it.
// Correlation id must be first so that exception logs and the ProblemDetails traceId also carry the id.
// UseExceptionHandler must be before the endpoints so exceptions thrown by handlers are caught and turned into ProblemDetails (Day 4 replaced the Day 2 try/catch middleware).
app.UseCorrelationId();              // 1. first — sets TraceIdentifier + Serilog context
app.UseSerilogRequestLogging();      // 2. logs request with correlation id
app.UseExceptionHandler();           // 3. GlobalExceptionHandler -> ProblemDetails
app.UseRequestTiming();              // 4. measures elapsed time
// DAY 3 (R7) - Authentication (who are you?) MUST come before Authorization (what may you do?), and both before the endpoints.
app.UseAuthentication();
app.UseAuthorization();

// DAY 2/3 - Development only: apply EF migrations automatically (Day 3, creates + seeds the SQLite file) and expose OpenAPI + Scalar UI (Day 2).
// Not done in Production because schema changes there should be a deliberate deployment step.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    await db.Database.MigrateAsync();

    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

// DAY 1 - simple endpoints kept from Day 1: /ping (liveness check by hand) and /api/settings (proves the Options binding + env var override).
app.MapGet("/ping", () => "pong").AllowAnonymous();

app.MapGet("/api/settings", (IOptions<LibrarySettings> opts, IHostEnvironment env) =>
    new { opts.Value.AppName, opts.Value.LoanPeriodDays, Environment = env.EnvironmentName });

app.MapControllers();

// DAY 4 - live = "the process is up" (no dependencies checked, so a DB outage does not make the orchestrator restart the app).
// ready = "can serve traffic" (checks the database). Anonymous so orchestrators/load balancers can call them without a token.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = r => r.Tags.Contains("live") }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = r => r.Tags.Contains("ready") }).AllowAnonymous();

// Fake upstream catalogue: 503 on every second call (to watch the resilience retry)
var fakeCalls = 0;
app.MapGet("/fake-catalog/books/{isbn}", (string isbn) =>
{
    if (Interlocked.Increment(ref fakeCalls) % 2 == 0) return Results.StatusCode(503);
    return isbn.StartsWith("000") ? Results.NotFound() : Results.Ok(new { isbn, publisher = "Fake Press", pages = 320 });
}).AllowAnonymous();

app.Run();   