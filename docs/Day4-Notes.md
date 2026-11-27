# Day 4 – CQRS with MediatR (study notes)

> These are **reference answers for studying**. Rewrite them in your own words before submitting.
> **Note:** Login is implemented (`Features/Auth/Login`) together with Register; a wrong password and an unknown email both give the same 401.

## What we built and why
| Piece | Why |
|---|---|
| One request record + handler (+ validator) per use case in `Features/` | Each use case is a small, isolated unit; no big `BookService` growing forever |
| `ISender` in controllers | Controllers only know "send a request"; they don't depend on handlers |
| `LoggingBehavior` → `ValidationBehavior` → `TransactionBehavior` | Cross-cutting concerns written once and applied to every request |
| `ITransactionalCommand` marker | Only commands that change data get a transaction; queries don't |
| Validators vs domain rules | Validators check the *request* (format, ranges, ISBN unique). Business rules stay in entities (`Book.Lend`) |
| `GlobalExceptionHandler` + ProblemDetails | One place to map exceptions to 400/401/404/409/500 with a `traceId`; no try/catch in controllers |
| Health checks `/health/live`, `/health/ready` | Orchestrators ask "is it alive?" and "can it take traffic?" |
| `LoginCommand` + `LoginCommandValidator` | Not transactional (changes no data); throws `UnauthorizedException` -> 401 |
| Stretch: `BookCatalogClient` + resilience | Typed HttpClient with retry/timeout; a fake upstream returning 503 on every 2nd call proves the retry |
| MediatR pinned to 12.5.0 | Last Apache-2.0 version; v13+ needs a commercial licence |

Flow of `POST /api/loans`: controller → `Send(BorrowBookCommand)` → Logging → Validation → Transaction → handler → `Book.Lend` → save → commit.

## Explain it
**1. Command vs query? One of each.**
A command *changes* state (and may return the result); a query only *reads* and changes nothing. Command: `BorrowBookCommand`. Query: `GetBookByIdQuery`.

**2. Why does the controller depend on `ISender` and not the handler?**
So the controller is decoupled: it doesn't know which handler exists, and every request automatically passes through the pipeline behaviors (logging, validation, transaction). Handlers can be renamed/moved without touching controllers.

**3. Why is Validation before Transaction?**
Invalid input should be rejected *before* any database transaction is opened. This avoids opening/rolling back transactions for requests that could never succeed and keeps validation (cheap) separate from the handler work.

**4. Why doesn't `GetBookByIdQuery` implement `ITransactionalCommand`? What if it did?**
A query changes nothing, so it needs no transaction. If it did, every read would open a transaction, call `SaveChanges` and commit: extra database round-trips and locks for nothing.

**5. Why isn't "Standard member max 3 active loans" a FluentValidation rule?**
It is a *business rule* that depends on current data and must hold no matter how the code is reached (API, a background job, a test). It lives in the domain (`Member.CanBorrowMore`, `Book.Lend`), which throws `LibraryRuleException`. Validators are for checking the shape of the request.

**6. Why must a 500 never contain `exception.Message`? Where does the real error go?**
Messages and stack traces reveal internals (table names, file paths, library versions) that help attackers. The client gets a generic message plus a `traceId`; the real exception is logged on the server (`logger.LogError(exception, ...)`) and found using the `traceId`.

**7. `/health/live` vs `/health/ready`? Which checks the database?**
*Live* = the process is running (no dependencies checked); if it fails, restart the app. *Ready* = the app can serve traffic; it checks the database (`AddDbContextCheck`). If the DB is down, the app should be taken out of rotation but **not** restarted, which is why the database is only in *ready*.

**8. (Stretch) Why is retrying a GET fine but retrying a POST dangerous?**
GET is idempotent (same result however often you call it). A POST that creates something may have succeeded even though the response was lost, so a retry could create it twice (two orders).

## Spot the bug
**Bug 1 – registration**
```csharp
// <PackageVersion Include="MediatR" Version="14.0.0" />
cfg.RegisterServicesFromAssembly(typeof(Program).Assembly);
cfg.AddOpenBehavior(typeof(TransactionBehavior<,>));
cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);
```
1. **Version**: 14.0.0 needs a commercial licence – pin 12.5.0.
2. **Assembly**: `typeof(Program)` is the *Api* assembly; handlers and validators are in *Application*, so none are found (`No handler registered`, validators never run). Use `typeof(DependencyInjection).Assembly` in Application.
3. **Order**: Transaction first = outermost, so a transaction opens before validation, and logging is innermost so it misses the time/outcome of the others. Correct: Logging → Validation → Transaction.

**Bug 2 – exception handler**
```csharp
http.Response.StatusCode = ex is NotFoundException ? 404 : 500;
await http.Response.WriteAsJsonAsync(new { error = ex.Message, stack = ex.StackTrace }, ct);
return false;
```
1. `LibraryRuleException` (and validation/conflict errors) become **500** instead of 400 – only NotFound is mapped.
2. The client sees `ex.Message` and the **stack trace** → information leak. Send a generic detail and log the real exception.
3. `return false` means "not handled", so the framework continues with default handling (it can overwrite or duplicate the response). Return **true** after writing. Also use ProblemDetails (via `IProblemDetailsService`) with a `traceId`.

**Bug 3 – borrow validator + handler**
```csharp
(await members.GetWithLoansAsync(id, ct))!.Loans.Count(l => l.IsActive) < 3
...
var loan = book!.Lend(member!, DateTime.Now, request.Days ?? 14);
return loan.ToDto();
```
1. **Premium members**: the limit is hard-coded to 3, but Premium may have 5. Also this is a business rule duplicated in the validator; it belongs only in the domain (`Member.CanBorrowMore`).
2. **Unknown ids**: the `!` on a null book/member gives `NullReferenceException` → 500. Throw `NotFoundException` → 404.
3. **Time**: `DateTime.Now` is local time and untestable; use `TimeProvider.GetUtcNow().UtcDateTime`.
4. Also: nothing is saved (no `loans.Add`/`SaveChangesAsync`) and the command isn't an `ITransactionalCommand`, so no transaction/commit.
