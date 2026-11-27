# Day 2 – A proper Web API (study notes)

> These are **reference answers for studying**. Rewrite them in your own words before submitting.

## What we built and why
| Piece | Why |
|---|---|
| Controllers (`Books`, `Authors`, `Members`, `Loans`) | Replace minimal endpoints; one class per resource, attribute routing, `[ApiController]` behaviours |
| DTOs (`BookDto`, `LoanDto`, …) | The API contract is separate from entities: no leaking of internals, no over-posting, entities can change freely |
| ProblemDetails errors | One standard error shape (RFC 9457) instead of random strings. Day 2 used a middleware, Day 4 replaced it with `GlobalExceptionHandler` |
| OpenAPI + Scalar | Generated documentation and a UI to try endpoints. Enums as strings via `JsonStringEnumConverter` |
| `CorrelationIdMiddleware` | One id per request in the response header and in every log line, so a request can be traced |
| `ActionTimingFilter` | Action-level timing; needs MVC info (action name) |
| Paging/filter/sort | Never return unbounded lists; sort uses an allow-list |

## Explain it
**1. What does `[ApiController]` do? Three behaviours.**
(a) Automatic 400 with ProblemDetails when model validation fails (the action never runs). (b) Binding source inference: complex types come from the body, simple types from route/query. (c) Requires attribute routing. (Also: ProblemDetails for error status codes.)

**2. In `GET /api/loans?memberId=2&overdueOnly=true`, where does each value come from?**
Both come from the **query string**. Simple types (`int?`, `bool`) are bound from route values first and then the query string by inference; you can be explicit with `[FromQuery]`. Route values (like `{id}`) come from the path, complex objects from the body.

**3. Why `CreateBookRequest` when you have `Book`? Two reasons.**
(1) Security/contract: the client must not be able to set fields like `Id` (over-posting) and internals aren't exposed. (2) Decoupling: the API shape and validation rules can change independently from the entity/database. (Also: entities have private setters, so they can't be deserialized from JSON.)

**4. Why 201 and not 200? What does `Location` contain?**
201 Created says a new resource now exists. `Location` is the URL of that new resource, e.g. `/api/books/7`, so the client can fetch it. In the code that is `CreatedAtAction(nameof(GetBook), new { id }, dto)`.

**5. Why must sort be an allow-list?**
Sorting by whatever name the client sends means dynamic column/property access: errors (500) for unknown names, possible information leak (sorting by a hidden field) and injection risk in dynamic queries. An allow-list (`title`, `-title`, `year`, `-year`, default id) is safe and predictable.

**6. Correlation id first: what would you lose if it ran after the exception middleware?**
Exceptions (and their log lines and the error response) would be produced *before* the id was set, so error logs and ProblemDetails wouldn't carry the correlation id – exactly when you need it most.

**7. When use an action filter instead of middleware?**
When you need MVC context: the action name, action arguments, model state, the action result. My `ActionTimingFilter` logs the *action name*, which middleware can't know. Middleware is for things that apply to every request regardless of MVC (headers, correlation id).

## Spot the bug
**Bug A – BooksController**
```csharp
public class BooksController(LibraryStore store, IBookService books) : ControllerBase
{
    [HttpGet("{id}")]
    public Book GetById(int id) => store.Books.First(b => b.Id == id);

    [HttpPost]
    public IActionResult Create(CreateBookRequest request) { var created = books.Create(request); return Ok(created); }
}
```
1. Returns the **entity** `Book` (leaks internals) – return a `BookDto`.
2. `First()` throws `InvalidOperationException` for an unknown id → **500** instead of **404**. Use a service that throws `NotFoundException`.
3. Controller uses the data store directly = logic/data access in the controller. It should only call the service.
4. `Create` returns **200** instead of **201 + Location** (`CreatedAtAction`).
5. Smaller: no `{id:int}` constraint, no `async`/`CancellationToken`, no `[ProducesResponseType]`.

**Bug B – sorting/paging**
```csharp
var books = store.Books.Skip((p-1)*size).Take(size).OrderBy(b => b.Title);
var total = books.Count();
```
1. Skip/Take run **before** OrderBy: you sort only the 10 rows of the page, so page 2 isn't "the next titles alphabetically". Order → then page.
2. `Count()` is taken after paging, so `TotalCount` equals the page size. Count after filtering but **before** Skip/Take.
Correct order: filter → count → sort → skip → take.

**Bug C – CorrelationIdMiddleware**
```csharp
var id = Guid.NewGuid().ToString();
await next(context);
context.Response.Headers["X-Correlation-Id"] = id;
```
1. Always creates a new id and ignores the caller's `X-Correlation-Id`.
2. The header is set **after** `next`, when the response may have started (exception/ignored). Set it before `next` (or `OnStarting`). Also it never sets `TraceIdentifier` or pushes the id into Serilog's `LogContext`, so log lines don't contain it.
