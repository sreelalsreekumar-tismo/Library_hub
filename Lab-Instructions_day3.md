# Day 3 Lab: LibraryHub on EF Core, Clean Architecture and JWT

**Time:** 25 minutes in class + homework (finish before Friday)
**Goal:** move LibraryHub from the in-memory store to **EF Core + SQLite**, split it into a **4-project Clean Architecture** solution with **repositories and a unit of work**, and protect it with **JWT login, roles and an "own loans only" rule**.

> This lab is about *your own* LibraryHub, not TodoCollab. Use the demo in `Day-03-Data-Access-Auth/Demos/TodoCollab` as a reference for structure and patterns.

**In class:** R1 to R4 (structure, domain, EF Core, migrations). **Homework:** R5 to R8 (repositories, services, JWT, authorization), plus `ANSWERS.md`.

---

## AI usage rules for this lab

| ✅ Allowed (Claude or other AI tools) | ✋ You do this yourself |
|---|---|
| Scaffolding projects, `.csproj` files and folders | Decide **which project references which**, and be able to draw it |
| Writing entity configurations, DTOs and mapping methods | Run `dotnet ef migrations add` and **read every generated migration** |
| Explaining compiler, EF and 401/403 errors | Check every security setting: token validation, password hashing, middleware order |
| Generating seed data | Write `ANSWERS.md` **in your own words** (no AI text) |
| Suggesting LINQ queries | Find the bugs in "Spot the bug" **before** asking AI |

**Review rule:** in the review you may be asked to explain *any* file in your solution. If you can't explain it, it doesn't count as done.

---

## Starting point

Continue from your **Day 2 LibraryHub** Web API (controllers, DTOs, in-memory `LibraryStore`). The canonical model is in [LibraryHub-Lab-Track.md](../../00-Course-Overview/LibraryHub-Lab-Track.md).

**Behind?** Start fresh with the minimum model below and only `GET /api/books` + `POST /api/loans`. A correct structure matters more than the number of endpoints.

### Minimum domain model

| Entity | Properties | Rules |
|---|---|---|
| `Author` | `Id`, `Name` | Name required, max 150 |
| `Book` | `Id`, `Title`, `Isbn`, `PublishedYear`, `AuthorId`, `TotalCopies`, `Loans`, `AvailableCopies` (computed: `TotalCopies` − active loans, **not a column**) | ISBN unique; `TotalCopies` ≥ 1 |
| `Member` | `Id`, `Name`, `Email`, `Membership` (`Standard`/`Premium`), `Loans`, + today: `PasswordHash`, `Role` (`LibraryRole`: `Member`/`Librarian`) | Email unique; Standard max 3 active loans, Premium max 5 |
| `Loan` | `Id`, `BookId`, `MemberId`, `BorrowedAtUtc`, `DueAtUtc`, `ReturnedAtUtc?`, `Fee` | 14-day loan period; one active loan per book per member |

Today the business rules move **into the entities**:

- `Book.Lend(Member member, DateTime nowUtc, int loanDays = 14)` returns a `Loan`, or throws `LibraryRuleException` when no copy is available, the member is at their limit, or already has this book.
- `Loan.Return(DateTime nowUtc, decimal fee = 0)`. Calculating the late fee with your Day 1 policies is optional today.

---

## Target solution structure

```
LibraryHub/
  LibraryHub.slnx
  Directory.Build.props          net10.0, Nullable, ImplicitUsings
  Directory.Packages.props       central package versions
  src/
    LibraryHub.Domain/           Entities/ Enums/ Exceptions/
    LibraryHub.Application/      Abstractions/ Common/ Services/
    LibraryHub.Infrastructure/   Persistence/ (LibraryDbContext, Configurations/, Migrations/, Repositories/)
                                 Authentication/ (JwtOptions, JwtTokenGenerator, PasswordHasher)
    LibraryHub.Api/              Authorization/ Controllers/ Middleware/ Program.cs
```

References point **inward**:

```
Api ──► Application ──► Domain
 └────► Infrastructure ──► Application
```

```bash
dotnet new sln -n LibraryHub                       # creates LibraryHub.slnx
dotnet new classlib -n LibraryHub.Domain -o src/LibraryHub.Domain
dotnet sln add src/LibraryHub.Domain
dotnet add src/LibraryHub.Application reference src/LibraryHub.Domain
dotnet tool install --global dotnet-ef             # once
```

---

## Requirements

### R1: Solution structure (in class, ≈8 min)

1. Four projects with the references above. `LibraryHub.Domain` references **nothing**.
2. `Directory.Build.props` with the shared settings; remove them from the `.csproj` files.
3. `Directory.Packages.props` with `ManagePackageVersionsCentrally`. `PackageReference` elements have **no** `Version`.
   - Infrastructure: `Microsoft.EntityFrameworkCore.Sqlite` 10.0.x
   - Api: `Microsoft.EntityFrameworkCore.Design` 10.0.x with `PrivateAssets=all`

### R2: Domain (in class, ≈8 min)

1. Entities in `LibraryHub.Domain`: private setters, validating constructors, a private parameterless constructor for EF. **No base class**: each entity declares its own `Id`.
2. `Book.Loans` is an `IReadOnlyCollection<Loan>` over a private `List<Loan> _loans`. Same for `Member.Loans`.
3. Implement `Book.Lend(...)` and `Loan.Return(...)`.

### R3: EF Core (in class if time allows, else homework)

1. `LibraryDbContext` in `Infrastructure/Persistence` with a `DbSet` per entity. It implements `IUnitOfWork`.
2. One `IEntityTypeConfiguration<T>` per entity:
   - required fields and max lengths
   - **unique indexes** on `Book.Isbn` and `Member.Email`
   - `Membership` and `Role` stored as **strings**
   - `AvailableCopies` and other computed properties **ignored**
   - deliberate delete behaviours for Author → Books, Book → Loans, Member → Loans (justify them in `ANSWERS.md`)
3. Connection string `"Default": "Data Source=libraryhub.db"`. Register with `AddDbContext` inside an `AddInfrastructure(...)` extension method.
4. SQL logging in `appsettings.Development.json`: `"Microsoft.EntityFrameworkCore.Database.Command": "Information"`.

### R4: Migrations and seeding (homework)

1. Create `InitialCreate` **without** `PasswordHash` and `Role` (you add those in R7):

   ```bash
   dotnet ef migrations add InitialCreate -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api -o Persistence/Migrations
   ```

2. **Read the migration.** Find your unique indexes and `onDelete` settings.
3. Seed 3 authors and 6 books with `UseAsyncSeeding` (and a `UseSeeding` twin), only when the database is empty.
4. In `Program.cs` (Development only): create a scope and call `MigrateAsync()`.

### R5: Repositories and unit of work (homework)

1. In **Application/Abstractions/Persistence**: `IRepository<T>` (`GetByIdAsync`, `Add`, `Remove`), `IBookRepository` (`GetWithLoansAsync`, `IsbnExistsAsync`, `SearchAsync`), `IMemberRepository` (`GetWithActiveLoansAsync`, `GetByEmailAsync`, `EmailExistsAsync`), `ILoanRepository`, `IUnitOfWork`.
2. Implementations in **Infrastructure/Persistence/Repositories**. `SearchAsync` is a **projection** to `BookDto` (filtering and the available-copies count happen in SQL). Methods that load data you will change are **tracked**.
3. Register repositories as **Scoped**. `IUnitOfWork` must resolve to the **same** `LibraryDbContext` instance.

### R6: Services, DTOs and controllers (homework)

1. `BookService` (search, get, create) and `LoanService` (`BorrowAsync`, `ReturnAsync`, `GetAsync`, `GetActiveForMemberAsync`). Services use repositories + `IUnitOfWork` + `TimeProvider`, never `DateTime.UtcNow`. **One `SaveChangesAsync` per use case.**
2. Response DTOs (records) with manual `ToDto()` mapping. No entity ever leaves a controller.
3. A simple exception-mapping middleware: `NotFoundException` → 404, `ConflictException` → 409, `LibraryRuleException` → 400, everything else → 500 with no internal details.

### R7: Authentication with JWT (homework)

1. Add `PasswordHash` and `Role` to `Member`, then create the **`AddAuthentication`** migration. **Read it**: what default value does EF give the new `Role` column for existing rows? Fix it if needed.
2. `JwtOptions` bound from a `Jwt` section, validated with `ValidateOnStart` (signing key ≥ 32 characters). Keep the real key in user secrets.
3. `PasswordHasher` wrapping `PasswordHasher<Member>`; `JwtTokenGenerator` with claims `sub`, `email`, `name`, `role`.
4. `POST /api/auth/register` (new accounts are always `Member` + `Standard`) and `POST /api/auth/login`. Unknown email and wrong password return the **same** 401.
5. `AddJwtBearer` validating issuer, audience, signing key and lifetime, with `MapInboundClaims = false` and `RoleClaimType = "role"`.
6. Seed: `librarian@libraryhub.local` / `Librarian@123` (Librarian), `member1@libraryhub.local` and `member2@libraryhub.local` / `Member@123`.

### R8: Authorization (homework)

1. **Secure by default:** a fallback policy that requires an authenticated user. Auth endpoints are `[AllowAnonymous]`.
2. Policy **`LibrarianOnly`** (role `Librarian`) on `POST /api/books`.
3. **Own loans only:** a `LoanOperationRequirement` + `LoanAuthorizationHandler`. Librarians may view and return any loan; members only their own.
4. Members may only borrow for themselves and only see their own `GET /api/members/{id}/loans`.

| Method | Route | Who | Result |
|---|---|---|---|
| POST | `/api/auth/register`, `/api/auth/login` | anyone | 200 / 401 / 409 |
| GET | `/api/books?title=&authorId=` | logged in | 200, `BookDto` list |
| GET | `/api/books/{id}` | logged in | 200 / 404 |
| POST | `/api/books` | Librarian | 201 / 400 / 403 / 409 |
| POST | `/api/loans` `{ bookId, memberId }` | own id, or Librarian | 201 / 400 / 403 / 404 |
| GET | `/api/loans/{id}` | owner or Librarian | 200 / 403 / 404 |
| POST | `/api/loans/{id}/return` | owner or Librarian | 200 / 403 / 404 / 409 |
| GET | `/api/members/{id}/loans` | own id, or Librarian | 200 / 403 |

---

## Acceptance checklist

- [ ] `dotnet build` succeeds with 0 errors; `LibraryHub.Domain.csproj` has no references
- [ ] Deleting `libraryhub.db` and starting the API recreates and seeds the database
- [ ] `dotnet ef migrations has-pending-model-changes -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api` reports no changes
- [ ] Data survives an API restart
- [ ] Duplicate ISBN returns **409**, not 500
- [ ] Borrowing the last copy works; borrowing it again returns **400** with a clear message
- [ ] A Standard member's 4th active loan is rejected; returning a loan twice returns **409**
- [ ] Without a token every endpoint except register/login returns **401**
- [ ] member1 creating a book → **403**; the librarian → **201**
- [ ] member2 viewing member1's loan → **403**
- [ ] The console shows SQL with a `WHERE` clause for `GET /api/books?title=...`
- [ ] `ANSWERS.md` exists at the solution root

---

## Explain it (`ANSWERS.md`, in your own words)

1. Why is `LibraryDbContext` registered as **Scoped**? What would go wrong as a Singleton?
2. Draw your 4 projects and their references. Why does `IBookRepository` live in Application and not in Infrastructure?
3. Copy the `CreateTable` call for `Loans` from your migration and explain each `onDelete` value.
4. Name one query that uses a projection or `AsNoTracking()`, and one that must be tracked. Why?
5. In `LoanService.BorrowAsync`, how many times is `SaveChangesAsync` called, and why does that matter if something fails halfway?
6. What did EF generate as the default for the new `Role` column in `AddAuthentication`? What did you change and why?
7. What is the difference between a **401** and a **403** in your API? Give one request that produces each.
8. Why can't "members may only return their own loans" be expressed with a role or a policy alone?

---

## Spot the bug

Each snippet "came from an AI assistant", compiles, and looks fine. Find the bug(s), explain the effect, and write the fix in `ANSWERS.md`.

### Bug hunt 1: "Borrowing works but nothing is saved"

```csharp
public async Task<LoanDto> BorrowAsync(BorrowRequest request, CancellationToken ct)
{
    var book = await db.Books
        .AsNoTracking()
        .Include(b => b.Loans)
        .FirstOrDefaultAsync(b => b.Id == request.BookId, ct)
        ?? throw new NotFoundException("Book", request.BookId);

    var member = await members.GetWithActiveLoansAsync(request.MemberId, ct)
        ?? throw new NotFoundException("Member", request.MemberId);

    var loan = book.Lend(member, clock.GetUtcNow().UtcDateTime);
    await unitOfWork.SaveChangesAsync(ct);
    return loan.ToDto();
}
```

### Bug hunt 2: "Sometimes it crashes at startup, sometimes nothing is saved"

```csharp
services.AddDbContext<LibraryDbContext>(o => o.UseSqlite(config.GetConnectionString("Default")));

services.AddSingleton<IBookRepository, BookRepository>();
services.AddScoped<IMemberRepository, MemberRepository>();
services.AddScoped<IUnitOfWork, LibraryDbContext>();
```

Hint: there are **two** problems.

### Bug hunt 3: "Everyone gets 401, even with a valid token"

```csharp
app.UseMiddleware<ExceptionMappingMiddleware>();
app.UseAuthorization();
app.UseAuthentication();
app.MapControllers();
```

### Bug hunt 4: "Works on my machine"

```csharp
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("secret"));

options.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = false,
    ValidateAudience = false,
    ValidateLifetime = false,
    IssuerSigningKey = key
};
```

Hint: count the problems. There are at least three.

---

## Stretch goals

1. **Audit fields:** an `IAuditable` interface on `Loan` and `Member` plus a `SaveChangesInterceptor` that sets `CreatedAtUtc`/`UpdatedAtUtc` from `TimeProvider`.
2. **Keyset paging:** `GET /api/books?afterId=10&size=5`.
3. **Safe rename:** rename `Member.Name` to `FullName`, and make sure the migration uses `RenameColumn`, not drop + add.
4. **Complex type:** an `Address` record on `Member` mapped with `ComplexProperty`.
5. **`/api/auth/me`** returning the current member from the token's `sub` claim.
