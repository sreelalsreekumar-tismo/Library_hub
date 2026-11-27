# Day 1 – Foundations (study notes)

> These are **reference answers for studying**. The lab says ANSWERS.md must be in your own words, so rewrite them yourself before submitting.

## What we built and why
| Piece | Where | Why |
|---|---|---|
| Solution + `Directory.Build.props` | root | One place for `net10.0`, nullable, implicit usings instead of repeating in each csproj |
| `LibrarySettings` + Options pattern | `Api/Options` | Typed config instead of magic strings; `ValidateOnStart` makes the app fail fast on bad config |
| `AddLibraryServices()` | `Api/Extensions` | All registrations in one method keeps `Program.cs` readable. `TimeProvider` is a singleton (stateless clock) |
| `RequestTimingMiddleware` | `Api/Middleware` | Adds `X-Elapsed-Ms`; shows how middleware wraps the pipeline |
| Serilog | `Program.cs`, `appsettings.json` | Structured logs to console and rolling file, configured without recompiling |
| `/ping`, `/api/settings` | `Program.cs` | Proves middleware branches and that env vars override `appsettings.json` |

(The Day 1 in-memory `LibraryStore`, `LoanService` and keyed late-fee policies were replaced by Day 3's EF Core code and Day 4's MediatR handlers, so they no longer exist in this project.)

## Explain it
**1. What happens between `CreateBuilder` and `app.Run()`? Three phases?**
(1) *Builder phase*: create the builder, configuration, logging, register services. (2) *Build*: `builder.Build()` freezes the service collection and creates the `app`. (3) *Pipeline phase*: add middleware and map endpoints, then `Run()` starts the server and blocks.

**2. Why is `LibraryStore` a singleton and `LoanService` scoped? What if the store were scoped?**
The store held the data, so every request had to see the same instance. `LoanService` holds no data and is created per request. If the store were scoped, each request would get a new empty store and changes would vanish after the request.
(Day 3 equivalent: the DbContext is scoped, because it is *not* thread-safe and tracks changes per request.)

**3. When use `IOptionsSnapshot<T>` or `IOptionsMonitor<T>` instead of `IOptions<T>`?**
`IOptions<T>` reads the config once. `IOptionsSnapshot<T>` (scoped) re-reads at each request, good for web apps whose config file can change. `IOptionsMonitor<T>` (singleton) gives the current value at any time plus a change callback, good for singletons/background services.

**4. Env var `LibrarySettings__AppName` vs `appsettings.json`: which wins?**
The environment variable. Configuration providers are layered and later providers override earlier ones (json files, then env vars, then command line). `__` in an env var name means the `:` section separator.

**5. Why `"Member {MemberId} borrowed book {BookId}"` and not `$"..."`?**
A message template keeps `MemberId` and `BookId` as separate structured properties, so you can filter/search by them. Interpolation produces one flat string, loses the properties and builds the string even when the log level is off.

**6. Why set the header in `Response.OnStarting` and not after `await next`?**
Once the response has started (headers sent) they cannot be changed. After `next` returns, the endpoint may already have written the body. `OnStarting` runs just before headers are sent, so the header is still allowed.

## Spot the bug
**Bug 1 – singleton depends on scoped**
```csharp
public class BookReportCache(LoanService loans) { ... }
services.AddScoped<LoanService>();
services.AddSingleton<BookReportCache>();
```
- *Wrong*: captive dependency. A singleton holds a scoped service.
- *Runtime*: with scope validation (default in Development) the app throws at startup; otherwise the first `LoanService` lives forever, stale, shared by all requests.
- *Fix*: make `BookReportCache` scoped, or inject `IServiceScopeFactory` and create a scope when needed.

**Bug 2 – header after `next`**
```csharp
await next(context);
context.Response.Headers["X-Elapsed-Ms"] = ...;
```
- *Wrong*: headers are set after the response may have started.
- *Runtime*: `InvalidOperationException` / headers silently missing ("response has already started").
- *Fix*: `context.Response.OnStarting(() => { ...set header...; return Task.CompletedTask; });` before `await next`.

**Bug 3 – interpolated log message**
```csharp
logger.LogInformation($"Member {memberId} borrowed book {bookId}");
```
- *Wrong*: not a template.
- *Runtime*: works, but no structured properties, can't query by member, string allocated even if the level is disabled.
- *Fix*: `logger.LogInformation("Member {MemberId} borrowed book {BookId}", memberId, bookId);`

**Bug 4 – wrong section name**
```csharp
.BindConfiguration("Library");   // json section is "LibrarySettings"
```
- *Wrong*: the section name does not match.
- *Runtime*: binds nothing; defaults/empty values are used (with `[Required]` + `ValidateOnStart` the app fails to start with a confusing error).
- *Fix*: `.BindConfiguration(LibrarySettings.SectionName)` – one constant used everywhere.

**Bug 5 – middleware that never calls `next`**
```csharp
app.Use(async (context, next) =>
{
    context.Response.Headers["X-App"] = "LibraryHub";
    // ...   <- no await next()
});
app.MapGet("/api/books", ...);
```
- *Wrong*: `next` is never called.
- *Runtime*: the pipeline stops here; `/api/books` is never reached and the client gets an empty 200.
- *Fix*: `await next();` after setting the header.
