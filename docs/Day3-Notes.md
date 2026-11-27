# Day 3 – EF Core, Clean Architecture (and JWT) (study notes)

> These are **reference answers for studying**. Rewrite them in your own words before submitting.
> **Note:** JWT login (R7) and authorization (R8) ARE implemented in this project: see `Api/Extensions/AuthExtensions.cs`, `Api/Authorization/Authorization.cs`, `Infrastructure/Authentication/` and the `AddAuthentication` migration.

## What we built and why
| Piece | Why |
|---|---|
| 4 projects: Domain ← Application ← Infrastructure, Api | Dependencies point inward. Domain references nothing; Application defines interfaces; Infrastructure implements them (dependency inversion) |
| Entities with private setters and validating constructors | An entity can never be invalid; rules (`Book.Lend`, member loan limit) live next to the data |
| `LibraryDbContext` + one `IEntityTypeConfiguration` per entity | Fluent API keeps EF details out of Domain; unique indexes on ISBN and Email, enums stored as strings, computed properties ignored |
| Migrations + seeding | Schema as code; seed only when the DB is empty; `MigrateAsync()` in Development |
| Repositories + `IUnitOfWork` | Application talks to interfaces, not EF. Repositories change tracked state, the unit of work saves once |
| `AddInfrastructure()` | DbContext scoped; `IUnitOfWork` must resolve to the **same** context instance |
| `PasswordHash` + `Role` on `Member`, JWT login, `LibrarianOnly` policy, `OwnerOrLibrarian` resource check | Authentication (who are you?) and authorization (what may you do?); secure by default with a fallback policy |

Key rule chain: `Api → Application → Domain`, `Infrastructure → Application`.

## Explain it
**1. Why is `LibraryDbContext` Scoped? What if Singleton?**
A DbContext is a short-lived unit of work and is **not thread-safe**. Scoped = one per request. As a singleton, concurrent requests would share one context (thread-safety errors), its change tracker would grow forever and return stale data, and one failed save would affect all requests.

**2. Draw the 4 projects. Why does `IBookRepository` live in Application?**
`Api → Application → Domain`; `Api → Infrastructure → Application`. The interface is a *need* of the use cases, so it belongs to the inner layer that uses it. Infrastructure implements it. This way Application never depends on EF Core and can be tested with fakes.

**3. Explain each `onDelete` in the Loans `CreateTable`.**
Check your generated migration (`Persistence/Migrations/..._InitialCreate.cs`). Ours: Loan→Book `Restrict`, Loan→Member `Restrict` (a book or member with loans cannot be deleted, protecting history). Book→Author is `Cascade` (deleting an author deletes their books). `Restrict` means the database refuses the delete if children exist; `Cascade` deletes the children.

**4. One query with projection/`AsNoTracking`, one that must be tracked.**
`BookRepository.IsbnExistsAsync` and `SearchAsync` are read-only → `AsNoTracking`/projection to DTO (cheaper, no tracking). `GetWithLoansAsync` / `GetWithActiveLoansAsync` are used before `Lend`/`Return` and then saved, so they **must be tracked** or EF won't see the changes.

**5. How often is `SaveChangesAsync` called in `BorrowAsync`, and why does it matter?**
Ideally **once per use case**. One call = one database transaction, so if something fails halfway, nothing is saved. Several calls could leave half-finished data. (In Day 4 the `TransactionBehavior` also wraps the command in an explicit transaction.)

**6. What default did EF generate for the new `Role` column?**
In `AddAuthentication` EF generated `defaultValue: ""` for `Role` (a non-nullable string). That is not a valid `LibraryRole`, so existing members would have an invalid role. I changed it to `defaultValue: "Member"` so existing rows stay valid (see the comment in the migration).

**7. 401 vs 403?**
401 = "I do not know who you are" (no or invalid token), e.g. `GET /api/books` without a token, or a wrong password at login. 403 = "I know who you are, but you may not do this", e.g. member1 calling `POST /api/books`, or member2 reading member1's loan.

**8. Why can't "members may only return their own loans" be a role/policy alone?**
A role says *what kind of user* you are, but this rule depends on the **data** (does `loan.MemberId` equal the caller's id?). So it needs resource-based authorization (`IAuthorizationService` with a handler/requirement that receives the loan).

## Spot the bug
**Bug 1 – "Borrowing works but nothing is saved"**
```csharp
var book = await db.Books.AsNoTracking().Include(b => b.Loans)...;
var member = await members.GetWithActiveLoansAsync(...);
var loan = book.Lend(member, now);
await unitOfWork.SaveChangesAsync(ct);
```
- *Wrong*: `AsNoTracking` means EF doesn't track the book, and the new `Loan` is never added (`loans.Add(loan)` is missing), so `SaveChanges` has nothing (or only part) to write. Also the service uses `db` directly instead of the repository.
- *Effect*: returns a DTO as if it worked, but the database is unchanged.
- *Fix*: load with the tracked repository method (`GetWithLoansAsync`), call `loanRepository.Add(loan)`, then `SaveChangesAsync`.

**Bug 2 – "Sometimes crashes at startup, sometimes nothing is saved"**
```csharp
services.AddSingleton<IBookRepository, BookRepository>();
services.AddScoped<IUnitOfWork, LibraryDbContext>();
```
1. A **singleton** repository depends on the **scoped** DbContext (captive dependency): scope validation throws at startup, otherwise one context is shared forever.
2. `AddScoped<IUnitOfWork, LibraryDbContext>()` creates a **second** DbContext instance, different from the one the repositories use, so `SaveChanges` saves nothing. (We hit exactly this in the project.)
- *Fix*: repositories `AddScoped`; `services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<LibraryDbContext>());`

**Bug 3 – "Everyone gets 401 with a valid token"**
```csharp
app.UseMiddleware<ExceptionMappingMiddleware>();
app.UseAuthorization();
app.UseAuthentication();
app.MapControllers();
```
- *Wrong*: `UseAuthorization` runs **before** `UseAuthentication`. Authorization runs with no authenticated user yet.
- *Fix*: `UseAuthentication()` first, then `UseAuthorization()`, both before `MapControllers()`.

**Bug 4 – "Works on my machine"**
```csharp
new SymmetricSecurityKey(Encoding.UTF8.GetBytes("secret"));
ValidateIssuer = false, ValidateAudience = false, ValidateLifetime = false
```
1. Key `"secret"` is far too short (HMAC-SHA256 needs ≥ 32 bytes to be safe) and trivial to guess.
2. The key is hard-coded in source – it should come from user secrets/environment/key vault.
3. Issuer, audience and lifetime are not validated: tokens from any issuer or for any audience are accepted, and **expired tokens never expire**.
- *Fix*: long random key from secrets, validate issuer + audience + lifetime (+ signing key), validate options on start.
