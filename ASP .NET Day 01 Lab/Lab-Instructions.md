# Day 1 Lab: LibraryHub foundations

**Time-box:** 30 minutes in class, the rest as homework before Day 2 (Monday)
**Goal:** create the **LibraryHub** solution and wire up everything *around* the domain: hosting, configuration with the Options pattern, Dependency Injection with the right lifetimes, keyed services, custom middleware and Serilog.

> This lab is about *your own* LibraryHub app, not TodoCollab. Use the TodoCollab demo (`Day-01-Foundations/Demos/TodoCollab`) as a reference for patterns.

---

## AI usage rules for this lab

| ✅ Allowed (Claude or other AI tools) | ✋ You must do this yourself |
|---|---|
| Creating the solution and projects with the CLI | Decide the **lifetime** of every service and explain why |
| Writing the `appsettings.json` Serilog section | Decide the **order** of the middleware in `Program.cs` |
| Explaining compiler and startup errors | Write `ANSWERS.md` **in your own words** (no AI text) |
| Writing the endpoint lambdas | Find the bugs in "Spot the bug" **before** asking AI |

**Review rule:** the trainer may ask you to explain any file. If you can't explain it, it doesn't count as done.

---

## Starting point

- The domain classes are given: copy `Day-01-Foundations/Lab/Starter/Domain/` into your API project as `src/LibraryHub.Api/Domain/`. They use the namespace `LibraryHub.Api.Domain`.
- The canonical model and the rules are in [LibraryHub-Lab-Track.md](../../00-Course-Overview/LibraryHub-Lab-Track.md).
- You don't need to change the domain classes today.

### Minimum starting model (if you fall behind)

If time is short, get this working first, then add the rest:

1. `dotnet new web -o src/LibraryHub.Api` and copy in the `Domain/` folder.
2. A singleton `LibraryStore` with two books.
3. `GET /api/books` returning the books.

---

## Target structure at the end of the day

```
LibraryHub/
├── LibraryHub.slnx
├── Directory.Build.props          net10.0, nullable, implicit usings
└── src/
    └── LibraryHub.Api/
        ├── Domain/                from the starter
        ├── Data/LibraryStore.cs
        ├── Extensions/ServiceCollectionExtensions.cs   AddLibraryServices()
        ├── Middleware/RequestTimingMiddleware.cs
        ├── Options/LibrarySettings.cs
        ├── Services/LoanService.cs
        ├── appsettings.json
        └── Program.cs
```

---

## Tasks

### Task 1: Solution and hosting (10 min)

1. Create the solution with the CLI: `dotnet new sln -n LibraryHub`, then `dotnet new web -o src/LibraryHub.Api` and `dotnet sln add src/LibraryHub.Api`.
2. Add a `Directory.Build.props` at the solution root with `net10.0`, `Nullable` and `ImplicitUsings`, and remove those three settings from the `.csproj`.
3. In `Properties/launchSettings.json`, set the `http` profile to `http://localhost:5090`.
4. Run it with `dotnet run --project src/LibraryHub.Api`.

### Task 2: Configuration and Options (10 min)

1. Create `Options/LibrarySettings` with `AppName` (`[Required]`) and `LoanPeriodDays` (`[Range(1, 60)]`, default 14), and a `SectionName` constant.
2. Add the section to `appsettings.json`.
3. Register it with `AddOptions<LibrarySettings>().BindConfiguration(...).ValidateDataAnnotations().ValidateOnStart()`.
4. Prove validation works: set `LoanPeriodDays` to `0`, run the app, read the error, then put it back.
5. Override a value with an environment variable (`LibrarySettings__AppName`) and check the result in `GET /api/settings`.

### Task 3: Dependency Injection (10 min)

Create an extension method `AddLibraryServices()` in `Extensions/ServiceCollectionExtensions.cs` and register:

| Service | Lifetime | Why |
|---|---|---|
| `LibraryStore` (in-memory lists, seeded with 2 authors, 2 books, 2 members) | Singleton | Every request must see the same data |
| `TimeProvider.System` | Singleton | Stateless, shared clock |
| `LoanService` (`Borrow`, `Return`) | Scoped | One per request; it holds no state between requests |
| `ILateFeePolicy`: `StandardLateFeePolicy` with key `"standard"`, `PremiumLateFeePolicy` with key `"premium"` | Keyed singleton | Two implementations of one interface, picked by name |

`LoanService` gets both policies with `[FromKeyedServices("standard")]` and `[FromKeyedServices("premium")]`, and uses the member's `Membership` to pick one when a loan is returned. It uses `LibrarySettings.LoanPeriodDays` and `TimeProvider` when it creates a loan.

### Task 4: Endpoints (5 min)

Use minimal API endpoints in `Program.cs` (controllers come on Day 2):

- `GET /api/books` returns `Id`, `Title`, `Isbn`, `AuthorId`, `TotalCopies` and `AvailableCopies` for every book.
- `GET /api/settings` returns `AppName`, `LoanPeriodDays` and the environment name.

### Task 5: Middleware (5 min)

1. Write `RequestTimingMiddleware` that adds an `X-Elapsed-Ms` response header, plus a `UseRequestTiming()` extension method.
2. Add a `/ping` branch with `app.Map` that answers `pong`.

### Task 6: Serilog (5 min)

1. Add `Serilog.AspNetCore` and call `builder.Services.AddSerilog(...)` with `ReadFrom.Configuration`.
2. Configure a console sink and a rolling file sink `logs/libraryhub-.log` in `appsettings.json`.
3. Add `app.UseSerilogRequestLogging()`.
4. In `LoanService`, log borrow and return events with **message templates**, e.g. `"Member {MemberId} borrowed book {BookId}"`.

### Stretch goals

- `POST /api/loans` with `{ "memberId": 1, "bookId": 2 }` calls `LoanService.Borrow` and returns 201. A `LibraryRuleException` becomes 400.
- `POST /api/loans/{id}/return` returns the fee.
- Add a `[LoggerMessage]` method for the borrow log line.
- Turn on `ValidateOnBuild` and `ValidateScopes` explicitly with `builder.Host.UseDefaultServiceProvider(...)`.

---

## Acceptance criteria

- [ ] `dotnet build` succeeds with no warnings.
- [ ] `GET /api/books` returns the seeded books, and the response has an `X-Elapsed-Ms` header.
- [ ] `GET /api/settings` shows the values from `appsettings.json`, and an environment variable can override them.
- [ ] `LoanPeriodDays = 0` stops the app at startup with a clear validation error.
- [ ] `GET /ping` returns `pong`.
- [ ] Every request writes one line to the console and to `logs/libraryhub-<date>.log`.
- [ ] Lifetimes match the table in Task 3, and all registrations are in `AddLibraryServices()`.
- [ ] `ANSWERS.md` is complete and your Spot-the-bug fixes are written down.

---

## Part 2: Explain it (no AI, write in `ANSWERS.md`)

Answer in 2–4 sentences each, in your own words.

1. What happens between `WebApplication.CreateBuilder(args)` and `app.Run()`? Name the three phases of `Program.cs`.
2. Why is `LibraryStore` a singleton and `LoanService` scoped? What would go wrong if `LibraryStore` were scoped?
3. You used `IOptions<LibrarySettings>`. When would you use `IOptionsSnapshot<T>` or `IOptionsMonitor<T>` instead?
4. `LibrarySettings__AppName` is set as an environment variable and `appsettings.json` also has `AppName`. Which value wins, and why?
5. Why do we write `"Member {MemberId} borrowed book {BookId}"` instead of `$"Member {memberId} borrowed book {bookId}"`?
6. Why does `RequestTimingMiddleware` set the header inside `Response.OnStarting(...)` instead of after `await next(context)`?

---

## Part 3: Spot the bug

Each snippet has at least one bug. Write down **what's wrong**, **what happens at runtime**, and **the fix**.

**Bug 1**

```csharp
public class BookReportCache(LoanService loans)
{
    public int ActiveLoans { get; private set; }
}

services.AddScoped<LoanService>();
services.AddSingleton<BookReportCache>();
```

**Bug 2**

```csharp
public async Task InvokeAsync(HttpContext context)
{
    var sw = Stopwatch.StartNew();
    await next(context);
    context.Response.Headers["X-Elapsed-Ms"] = sw.ElapsedMilliseconds.ToString();
}
```

**Bug 3**

```csharp
logger.LogInformation($"Member {memberId} borrowed book {bookId}");
```

**Bug 4**

```csharp
// appsettings.json has a "LibrarySettings" section
services.AddOptions<LibrarySettings>()
    .BindConfiguration("Library");
```

**Bug 5**

```csharp
app.Use(async (context, next) =>
{
    context.Response.Headers["X-App"] = "LibraryHub";
    // ...
});

app.MapGet("/api/books", (LibraryStore store) => store.Books);
```

---

## Part 4: Code review

At the end of the lab (or at the start of Day 2) the trainer picks two files from your solution, usually `Program.cs` and `ServiceCollectionExtensions.cs`, and asks you to walk through them: every registration, every lifetime, and the order of the middleware.
