# LibraryHub

A library management REST API built step by step over four lab days with **ASP.NET Core (.NET 10)**, **EF Core + SQLite**, **Clean Architecture** and **CQRS with MediatR**. Members borrow and return books; the business rules (copy availability, loan limits) live in the domain.

- [Quick start](#quick-start)
- [Architecture](#architecture)
- [What is in which folder](#what-is-in-which-folder)
- [How a request flows](#how-a-request-flows)
- [API endpoints](#api-endpoints)
- [Day by day](#day-by-day)
- [How to explore the project](#how-to-explore-the-project)
- [Configuration](#configuration)
- [Known gaps](#known-gaps)

## Quick start

Requirements: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet build LibraryHub.slnx
dotnet run --project src/LibraryHub.Api --launch-profile http
```

- API: http://localhost:5090
- API reference / try-it UI (Scalar): http://localhost:5090/scalar
- OpenAPI document: http://localhost:5090/openapi/v1.json
- Health: http://localhost:5090/health/live and http://localhost:5090/health/ready

In **Development** the app applies the EF Core migration on startup and seeds 3 authors and 6 books into `libraryhub.db` (created next to the Api project, git-ignored). Members are not seeded: create one first.

Try it:

```bash
# create a member
curl -X POST http://localhost:5090/api/members -H "Content-Type: application/json" \
  -d '{"name":"Ann","email":"ann@example.com","membership":"Standard"}'

# borrow book 1 for member 1 (default 14 days; "days" must be 1-30)
curl -X POST http://localhost:5090/api/loans -H "Content-Type: application/json" \
  -d '{"bookId":1,"memberId":1}'

# return the loan
curl -X POST http://localhost:5090/api/loans/1/return
```

## Architecture

Dependencies point **inwards**. The Domain knows nothing about anyone else.

```
            +---------------------+
            |   LibraryHub.Api    |  controllers, middleware, error handling, Program.cs
            +----------+----------+
                       |  uses                 uses
          +------------v-----------+   +--------------------------+
          | LibraryHub.Application |<--|  LibraryHub.Infrastructure|  EF Core, repositories, HTTP client
          +------------+-----------+   +--------------------------+
                       |  uses
              +--------v---------+
              |  LibraryHub.Domain |  entities + business rules
              +------------------+
```

| Project | Depends on | Role |
|---|---|---|
| `LibraryHub.Domain` | nothing | Entities and rules (`Book.Lend`, member loan limits), `LibraryRuleException` |
| `LibraryHub.Application` | Domain | Use cases (MediatR commands/queries), validators, pipeline behaviors, interfaces for repositories and the unit of work |
| `LibraryHub.Infrastructure` | Application | Implements those interfaces with EF Core + SQLite; typed HTTP client for the external catalogue |
| `LibraryHub.Api` | Application, Infrastructure | HTTP layer, wiring (`Program.cs`) |

Why: Application defines *what it needs* (for example `IBookRepository`); Infrastructure provides it. Application therefore never references EF Core, and handlers can be tested with fakes.

## What is in which folder

```
LibraryHub/
├── README.md
├── ANSWERS.md                  Day 4 acceptance checklist
├── LibraryHub.slnx             solution
├── Directory.Build.props       shared settings: net10.0, nullable, implicit usings
├── Directory.Packages.props    ALL package versions in one place (central package management)
├── docs/                       study notes per day: Explain-it + Spot-the-bug questions and answers
├── ASP .NET Day 01 Lab/        Day 1 lab instructions and starter files
├── Lab-Instructions_day3.md    Day 3 lab instructions
└── src/
    ├── LibraryHub.Domain/
    ├── LibraryHub.Application/
    ├── LibraryHub.Infrastructure/
    └── LibraryHub.Api/
```

### `src/LibraryHub.Domain/`: the business core
| Path | What it does |
|---|---|
| `Entities/Book.cs` | `Lend(member, nowUtc, days)` enforces: a copy is available, the member is under their limit, the member does not already hold this book. `Update(...)` edits a book. `AvailableCopies` is calculated, not stored |
| `Entities/Member.cs` | Standard = max 3 active loans, Premium = max 5 (`CanBorrowMore`) |
| `Entities/Loan.cs` | Due date = borrow date + days; `Return()` records return time and fee |
| `Entities/Author.cs` | Name required, max 150 |
| `Enums/` | `MembershipType` (Standard/Premium), `LibraryRole` |
| `Exceptions/LibraryRuleException.cs` | Thrown when a business rule is broken, becomes HTTP 400 |

Entities have private setters and validating constructors, so they cannot be put into an invalid state from outside.

### `src/LibraryHub.Application/`: the use cases
| Path | What it does |
|---|---|
| `Features/<Area>/<UseCase>/` | One folder per use case with the request record, the handler and (if needed) the validator. Areas: `Books`, `Members`, `Loans`, `Authors` |
| `Common/Behaviors/` | MediatR pipeline: `LoggingBehavior`, `ValidationBehavior`, `TransactionBehavior`, and the `ITransactionalCommand` marker |
| `Common/Exceptions/` | `NotFoundException` (404), `ConflictException` (409), `UnauthorizedException` (401) |
| `Abstractions/Persistence/` | `IRepository<T>`, `IBookRepository`, `IMemberRepository`, `ILoanRepository`, `IUnitOfWork`, `ITransaction` |
| `Abstractions/IBookCatalogClient.cs` | Contract for the external book catalogue |
| `Dtos/Responses.cs` | `BookDto`, `LoanDto`, `MemberDto`, `AuthorDto`, `PagedResponse<T>` |
| `Mappings/EntityMappings.cs` | Entity to DTO mapping (entities never leave the API) |
| `DependencyInjection.cs` | `AddApplication()`: registers MediatR, the behaviors (in order) and all validators |

### `src/LibraryHub.Infrastructure/`: the technical details
| Path | What it does |
|---|---|
| `Persistence/LibraryDbContext.cs` | EF Core context; also implements `IUnitOfWork` (save + transactions) |
| `Persistence/Configurations/` | One Fluent API configuration per entity: max lengths, unique indexes (ISBN, email), enum stored as text, delete behaviours |
| `Persistence/Migrations/` | `InitialCreate`: the database schema as code |
| `Persistence/Repositories/` | EF implementations of the repository interfaces |
| `Persistence/LibraryDbContextSeeder.cs` | Seeds 3 authors and 6 books when the database is empty |
| `Catalog/BookCatalogClient.cs` | Typed `HttpClient` that returns `null` on 404 |
| `Extensions/InfrastructureServiceCollectionExtensions.cs` | `AddInfrastructure()`: DbContext (scoped), repositories, unit of work |

### `src/LibraryHub.Api/`: the HTTP layer
| Path | What it does |
|---|---|
| `Program.cs` | Composition root: services, middleware order, endpoints, health checks, fake catalogue endpoint |
| `Controllers/` | `Books`, `Authors`, `Members`, `Loans`. Thin: they only call `sender.Send(...)`; no business logic and no try/catch |
| `ExceptionHandling/GlobalExceptionHandler.cs` | The one place that converts exceptions into ProblemDetails responses |
| `Middleware/` | `CorrelationIdMiddleware` (`X-Correlation-Id`), `RequestTimingMiddleware` (`X-Elapsed-Ms`) |
| `Filters/ActionTimingFilter.cs` | Logs how long each controller action took |
| `Options/LibrarySettings.cs` | Typed, validated configuration |
| `Extensions/ServiceCollectionExtensions.cs` | `AddLibraryServices`, `AddErrorHandling`, `AddLibraryHealthChecks`, `AddBookCatalog` |
| `appsettings*.json` | Connection string, Serilog, catalogue URL, library settings |
| `LibraryHub.Api.http` | Ready-made requests for the VS Code REST client |

## How a request flows

Example: `POST /api/loans` (borrow a book)

```
HTTP request
  -> CorrelationIdMiddleware        gives the request an id (also in every log line)
  -> Serilog request logging
  -> UseExceptionHandler            catches anything thrown below
  -> RequestTimingMiddleware        will add X-Elapsed-Ms
  -> LoansController.CreateLoan     binds JSON to BorrowBookCommand, calls sender.Send(command)
       -> LoggingBehavior           logs "Handling BorrowBookCommand" ... "Handled ... in N ms"
       -> ValidationBehavior        runs FluentValidation (e.g. days 1-30); failure = ValidationException
       -> TransactionBehavior       begins a DB transaction (commands only)
            -> BorrowBookCommandHandler
                 loads book + member, calls book.Lend(...)   <- business rules live here
                 saves, returns LoanDto
            <- SaveChanges + Commit (if the handler threw, nothing is committed)
  <- 201 Created + Location header
```

If anything throws, `GlobalExceptionHandler` maps it:

| Exception | HTTP | Typical cause |
|---|---|---|
| `ValidationException` | 400 + `errors` dictionary | empty title, ISBN not 13 digits, ISBN already exists, days = 45 |
| `LibraryRuleException` | 400 "Business rule violated" | no copies left, member at loan limit, already has the book |
| `UnauthorizedException` | 401 | (reserved for login, not used yet) |
| `NotFoundException` | 404 | unknown book/loan/member id |
| `ConflictException` | 409 | loan already returned, member email exists, deleting a book that is on loan |
| anything else | 500, generic message | the real exception is logged, never sent to the client |

Every error is a ProblemDetails JSON with a `traceId`.

## API endpoints

| Method | Route | Result |
|---|---|---|
| GET | `/api/books?search=&authorId=&availableOnly=&page=&pageSize=` | paged list (pageSize 1-50) |
| GET | `/api/books/{id}` | 200 / 404 |
| GET | `/api/books/{id}/catalog` | publisher and pages from the external catalogue (fake upstream by default) |
| POST | `/api/books` | 201 + Location / 400 / 404 (author) |
| PUT | `/api/books/{id}` | 200 / 400 / 404 |
| DELETE | `/api/books/{id}` | 204 / 404 / 409 (active loans) |
| GET | `/api/authors`, `/api/authors/{id}/books` | 200 |
| GET / POST | `/api/members` | list / create (201, 409 duplicate email) |
| GET | `/api/members/{id}/loans` | active loans of a member |
| GET | `/api/loans/{id}` | 200 / 404 |
| POST | `/api/loans` body `{bookId, memberId, days?}` | 201 / 400 / 404 |
| POST | `/api/loans/{id}/return` | 200 / 404 / 409 |
| GET | `/api/loans/member/{memberId}/active` | active loans |
| GET | `/api/settings`, `/ping` | settings echo, `pong` |
| GET | `/health/live`, `/health/ready` | liveness / readiness (database check) |
| GET | `/fake-catalog/books/{isbn}` | fake upstream: returns 503 on every second call to demonstrate retries |

## Day by day

### Day 1: Foundations (hosting, configuration, DI, middleware, logging)
- Solution and `Directory.Build.props` for shared settings.
- **Options pattern**: `LibrarySettings` bound from `appsettings.json`, validated at startup (`ValidateOnStart`), overridable by environment variable `LibrarySettings__AppName`.
- **Dependency injection** with deliberate lifetimes (singleton `TimeProvider`; scoped for per-request things).
- **Middleware**: `RequestTimingMiddleware` adds `X-Elapsed-Ms` (set in `OnStarting`, because headers can't change after the body starts); `/ping`.
- **Serilog** to console and a rolling file, using message templates for structured logs.
- *Replaced later:* the in-memory store, `LoanService` and keyed late-fee policies were superseded by Day 3 and 4.

### Day 2: A proper Web API
- **Controllers** with attribute routing and `[ApiController]` (automatic 400s for bad input).
- **DTOs**: the API contract is separate from the entities.
- **ProblemDetails** errors with a `traceId` (first via a middleware, replaced on Day 4).
- **OpenAPI + Scalar** docs; enums serialized as strings.
- **Correlation id** middleware first in the pipeline, plus a global **action filter** that logs action timings.
- Paging, filtering and an allow-listed sort.

### Day 3: EF Core + Clean Architecture
- Split into four projects with inward dependencies.
- **Rich domain model**: rules moved into entities (`Book.Lend`, loan limits), private setters.
- **EF Core + SQLite**: DbContext, per-entity configurations, unique indexes on ISBN and email, delete behaviours, migration `InitialCreate`, seeding, auto-migrate in Development.
- **Repositories + unit of work** so Application depends on interfaces only; `IUnitOfWork` resolves to the same scoped DbContext.
- *Not included in this project:* JWT login and role/ownership authorization (Day 3 R7/R8).

### Day 4: CQRS with MediatR
- **Commands and queries**, one folder per use case; the old `*Service` classes were deleted.
- **Pipeline behaviors** in this order: Logging -> Validation -> Transaction (validation runs before any transaction is opened).
- **FluentValidation** validators for input rules. Business rules stay in the domain.
- **`GlobalExceptionHandler`** replaces the try/catch middleware (table above).
- **Health checks**: `live` (process is up) and `ready` (database reachable).
- **MediatR is pinned to 12.5.0** (last Apache-2.0 version; v13+ needs a commercial licence). See the comment in `Directory.Packages.props`.
- **Stretch**: typed `HttpClient` for a book catalogue with the standard resilience handler (2 retries, 2 s attempt timeout, 10 s total) and a fake upstream that fails every second call.
- Security: patched versions of vulnerable transitive packages are pinned centrally.

## How to explore the project

Suggested reading order:

1. **Domain first**: `src/LibraryHub.Domain/Entities/Book.cs` (`Lend`) and `Member.cs`. These are the rules everything else protects.
2. **One use case end to end**: `src/LibraryHub.Application/Features/Loans/BorrowBook/BorrowBookCommand.cs` (request, handler, validator in one file), then `LoansController.cs`.
3. **The pipeline**: `Application/DependencyInjection.cs` and `Common/Behaviors/*`.
4. **Errors**: `Api/ExceptionHandling/GlobalExceptionHandler.cs`.
5. **Persistence**: `Infrastructure/Persistence/LibraryDbContext.cs`, `Configurations/`, `Repositories/`.
6. **Wiring**: `Api/Program.cs`, which shows the middleware order.

Hands-on:
- Open http://localhost:5090/scalar and try the endpoints.
- Search the code for `// DAY` to see a comment on each decision and the reason behind it.
- Watch the console while calling `POST /api/loans`: you will see `Handling BorrowBookCommand` and `Handled BorrowBookCommand in N ms`.
- Call `/api/books/{id}/catalog` a few times and watch the retry messages from the fake upstream.
- Try the failure cases: empty title + ISBN `"123"` (400 with both errors), `GET /api/books/9999` (404), `days: 45` (400), borrowing a book with no copies left (400), returning a loan twice (409).
- Read the study notes in [docs/](docs/) for the Explain-it and Spot-the-bug questions of each day.

## Configuration

`src/LibraryHub.Api/appsettings.json`:

| Key | Meaning |
|---|---|
| `ConnectionStrings:Default` | SQLite file, `Data Source=libraryhub.db` |
| `LibrarySettings:AppName`, `LoanPeriodDays` | validated at startup (`LoanPeriodDays` 1-60) |
| `BookCatalog:BaseUrl` | external catalogue, defaults to the built-in fake at `/fake-catalog/` |
| `Serilog` | console + `logs/libraryhub-.log` rolling file |

Override any value with an environment variable using `__`, for example `LibrarySettings__AppName=Test`.

Database commands (from the repo root):

```bash
dotnet ef migrations add <Name> -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api -o Persistence/Migrations
dotnet ef database update          -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api
```
Deleting `src/LibraryHub.Api/libraryhub.db` and restarting in Development recreates and reseeds it.

## Known gaps
- No authentication or authorization (no login, no roles, endpoints are open). `UnauthorizedException` and its 401 mapping are ready but unused.
- The fake catalogue URL points at `localhost:5090`; change `BookCatalog:BaseUrl` if you run on another port.
- No automated tests yet (ideas: validator tests with `FakeTimeProvider`, a `WebApplicationFactory` test).
