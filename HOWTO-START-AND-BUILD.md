# How to Start and Build LibraryHub From Scratch

This guide takes you from an **empty folder** to the **complete, running LibraryHub API**. It lists every command in order, shows what the folder structure looks like after each step, and explains *what each file is for and why it lives where it does*.

> How to use it: follow the parts in order, **type the commands exactly**, and create each file with the code shown. After every part there is a `dotnet build` check, so you always know whether you broke something. All code in this guide is copied from the finished, working project (it builds with 0 warnings).

## Contents
0. [What you need installed](#part-0-what-you-need-installed)
1. [Create the solution and the four projects](#part-1-create-the-solution-and-the-four-projects)
2. [Shared settings and NuGet packages](#part-2-shared-settings-and-nuget-packages)
3. [Domain project (the business rules)](#part-3-domain-project-the-business-rules)
4. [Application project (the use cases)](#part-4-application-project-the-use-cases)
5. [Infrastructure project (database, login, HTTP client)](#part-5-infrastructure-project-database-login-http-client)
6. [Api project (HTTP layer and Program.cs)](#part-6-api-project-http-layer-and-programcs)
7. [Create the database migration and run](#part-7-create-the-database-migration-and-run)
8. [Try the API](#part-8-try-the-api)
9. [What each lab day added](#part-9-what-each-lab-day-added)
10. [Common errors and fixes](#part-10-common-errors-and-fixes)
11. [Command cheat sheet and exam tips](#part-11-command-cheat-sheet-and-exam-tips)

---

## The big picture (read this first, 2 minutes)

LibraryHub is a REST API for a library: authors, books, members and loans. It is split into **4 projects** (layers). The arrows mean "may use":

```
LibraryHub.Api  ───────────►  LibraryHub.Application  ───────►  LibraryHub.Domain
      │                                  ▲
      └────►  LibraryHub.Infrastructure ─┘
```

| Layer | One-sentence purpose | Why it is separate |
|---|---|---|
| **Domain** | Entities (`Book`, `Member`, `Loan`, `Author`) and the business rules (`Book.Lend`) | Rules must not depend on a database or web framework |
| **Application** | The use cases (one class per action, with MediatR), validation, interfaces like `IBookRepository` | Describes *what* the app does without knowing *how* data is stored |
| **Infrastructure** | EF Core + SQLite, repositories, password hashing, JWT creation, the HTTP client | All the technical details live here and can be swapped |
| **Api** | Controllers, middleware, error handling, security setup, `Program.cs` | The only part that knows about HTTP |

A request travels: **Controller → MediatR → (Logging → Validation → Transaction) → Handler → Domain entity → Repository → Database**.

---

## Part 0: What you need installed

| Tool | Why | Check it works |
|---|---|---|
| **.NET 10 SDK** | builds and runs the project | `dotnet --version` (must start with `10.`) |
| **Git** (optional here) | version control | `git --version` |
| **VS Code** with the *C# Dev Kit* extension (or Visual Studio) | editor | – |
| **dotnet-ef** tool | creates database migrations | `dotnet ef --version` |

Install the EF tool once:

```bash
dotnet tool install --global dotnet-ef
```

> If you use Windows PowerShell, Command Prompt or Git Bash, all commands below work the same. Lines starting with `#` are comments, not commands.

---

## Part 1: Create the solution and the four projects

### Commands

```bash
# 1. Create the root folder and go into it
mkdir LibraryHub
cd LibraryHub

# 2. Create the solution file (in .NET 10 this creates LibraryHub.slnx)
dotnet new sln -n LibraryHub

# 3. Create the three class libraries and the web project, all inside src/
dotnet new classlib -n LibraryHub.Domain         -o src/LibraryHub.Domain
dotnet new classlib -n LibraryHub.Application    -o src/LibraryHub.Application
dotnet new classlib -n LibraryHub.Infrastructure -o src/LibraryHub.Infrastructure
dotnet new web      -n LibraryHub.Api            -o src/LibraryHub.Api

# 4. Delete the empty Class1.cs files the template creates
rm src/LibraryHub.Domain/Class1.cs src/LibraryHub.Application/Class1.cs src/LibraryHub.Infrastructure/Class1.cs
#    (PowerShell: Remove-Item src/LibraryHub.Domain/Class1.cs, ... or delete them in the editor)

# 5. Add all four projects to the solution
dotnet sln add src/LibraryHub.Domain
dotnet sln add src/LibraryHub.Application
dotnet sln add src/LibraryHub.Infrastructure
dotnet sln add src/LibraryHub.Api

# 6. Set up the references (who may use whom)
dotnet add src/LibraryHub.Application    reference src/LibraryHub.Domain
dotnet add src/LibraryHub.Infrastructure reference src/LibraryHub.Application
dotnet add src/LibraryHub.Api            reference src/LibraryHub.Application
dotnet add src/LibraryHub.Api            reference src/LibraryHub.Infrastructure
```

### What each command did
- `dotnet new sln` makes the **solution**: a list of projects that are built together.
- `dotnet new classlib` makes a **class library** (compiles to a `.dll`, cannot run by itself). Domain, Application and Infrastructure are libraries.
- `dotnet new web` makes the **runnable web app** (empty ASP.NET Core). It creates `Program.cs`, `appsettings.json`, `appsettings.Development.json`, and `Properties/launchSettings.json`.
- `-o src/...` puts each project in the `src` folder, so the root stays clean.
- `dotnet add ... reference ...` writes a `<ProjectReference>` into a `.csproj`. This is what enforces the architecture: **Domain references nothing**, so it can never accidentally use the database.

### Folder structure now

```
LibraryHub/
├── LibraryHub.slnx
└── src/
    ├── LibraryHub.Domain/
    │   └── LibraryHub.Domain.csproj
    ├── LibraryHub.Application/
    │   └── LibraryHub.Application.csproj      (references Domain)
    ├── LibraryHub.Infrastructure/
    │   └── LibraryHub.Infrastructure.csproj   (references Application)
    └── LibraryHub.Api/
        ├── LibraryHub.Api.csproj              (references Application + Infrastructure)
        ├── Program.cs
        ├── appsettings.json
        ├── appsettings.Development.json
        └── Properties/launchSettings.json
```

### Check

```bash
dotnet build LibraryHub.slnx      # "Build succeeded."
```

---

## Part 2: Shared settings and NuGet packages

Two files at the **solution root** control all projects at once.

### 2.1 `Directory.Build.props`: shared compiler settings
Create `LibraryHub/Directory.Build.props`. Purpose: every project gets `net10.0`, nullable reference types and implicit usings, so you do not repeat them in four `.csproj` files.

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>   ```

### 2.2 `Directory.Packages.props`: ONE place for all package versions
Create `LibraryHub/Directory.Packages.props`. This is **Central Package Management**: `.csproj` files list *which* package they use, this file says *which version*. Benefit: one version per package for the whole solution.

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <!-- Lets the pins below override vulnerable TRANSITIVE package versions -->
    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.0" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.0" />
    <PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="10.0.0" />
    <PackageVersion Include="Serilog.AspNetCore" Version="11.0.0" />
    <PackageVersion Include="Serilog.Sinks.Console" Version="6.1.1" />
    <PackageVersion Include="Serilog.Sinks.File" Version="7.0.0" />
    <PackageVersion Include="Scalar.AspNetCore" Version="3.2.0" />
    <!-- MediatR is PINNED to 12.5.0: the last Apache-2.0 release. v13+ requires a commercial licence.
         Do NOT "Update all" in the NuGet UI or accept AI-suggested bumps. -->
    <PackageVersion Include="MediatR" Version="12.5.0" />
    <PackageVersion Include="Microsoft.Extensions.Logging.Abstractions" Version="11.0.0" />
    <PackageVersion Include="FluentValidation.DependencyInjectionExtensions" Version="12.2.0" />
    <PackageVersion Include="Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore" Version="10.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Http.Resilience" Version="10.0.0" />
    <!-- Security pins for vulnerable transitive dependencies (NU1902/NU1903) -->
    <PackageVersion Include="Microsoft.OpenApi" Version="2.13.1" />
    <PackageVersion Include="SQLitePCLRaw.lib.e_sqlite3" Version="2.1.14" />
    <PackageVersion Include="System.Security.Cryptography.Pkcs" Version="10.0.15" />
    <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.15" />
    <PackageVersion Include="Microsoft.Extensions.Identity.Core" Version="10.0.15" />
    <PackageVersion Include="Microsoft.IdentityModel.JsonWebTokens" Version="8.23.0" />
    <PackageVersion Include="Microsoft.Extensions.Options.DataAnnotations" Version="10.0.15" />
  </ItemGroup>
</Project>
```

Things to understand in this file:
- **MediatR is pinned to 12.5.0.** Version 13 and later need a paid licence; 12.5.0 is the last free one. Never "update all".
- `CentralPackageTransitivePinningEnabled` plus the last three `PackageVersion` lines force **patched versions of packages that other packages pull in** (they had security warnings).

### 2.3 Replace the four `.csproj` files
Because versions now live in `Directory.Packages.props`, a `<PackageReference>` has **no Version**. Also remove `TargetFramework`, `Nullable` and `ImplicitUsings` (now in `Directory.Build.props`). Replace the content of each file:

**`src/LibraryHub.Domain/LibraryHub.Domain.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

**`src/LibraryHub.Application/LibraryHub.Application.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <PackageReference Include="MediatR" />
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" />
    <PackageReference Include="FluentValidation.DependencyInjectionExtensions" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\LibraryHub.Domain\LibraryHub.Domain.csproj" />
  </ItemGroup>

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

**`src/LibraryHub.Infrastructure/LibraryHub.Infrastructure.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" />
    <PackageReference Include="Microsoft.Extensions.Identity.Core" />
    <PackageReference Include="Microsoft.Extensions.Options.DataAnnotations" />
    <PackageReference Include="Microsoft.IdentityModel.JsonWebTokens" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\LibraryHub.Application\LibraryHub.Application.csproj" />
  </ItemGroup>
</Project>
```

**`src/LibraryHub.Api/LibraryHub.Api.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design">
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" />
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" />
    <PackageReference Include="Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore" />
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" />
    <PackageReference Include="Serilog.AspNetCore" />
    <PackageReference Include="Serilog.Sinks.Console" />
    <PackageReference Include="Serilog.Sinks.File" />
    <PackageReference Include="Scalar.AspNetCore" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\LibraryHub.Application\LibraryHub.Application.csproj" />
    <ProjectReference Include="..\LibraryHub.Infrastructure\LibraryHub.Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

> **Shortcut if you prefer commands:** with Central Package Management on, `dotnet add <project> package <name> --version <v>` adds the `<PackageVersion>` line for you. Equivalent commands:
> ```bash
> dotnet add src/LibraryHub.Application    package MediatR --version 12.5.0
> dotnet add src/LibraryHub.Application    package FluentValidation.DependencyInjectionExtensions --version 12.2.0
> dotnet add src/LibraryHub.Application    package Microsoft.Extensions.Logging.Abstractions --version 11.0.0
> dotnet add src/LibraryHub.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.0
> dotnet add src/LibraryHub.Infrastructure package Microsoft.Extensions.Identity.Core --version 10.0.15
> dotnet add src/LibraryHub.Infrastructure package Microsoft.IdentityModel.JsonWebTokens --version 8.23.0
> dotnet add src/LibraryHub.Infrastructure package Microsoft.Extensions.Options.DataAnnotations --version 10.0.15
> dotnet add src/LibraryHub.Api package Microsoft.EntityFrameworkCore.Design --version 10.0.0
> dotnet add src/LibraryHub.Api package Microsoft.AspNetCore.OpenApi --version 10.0.0
> dotnet add src/LibraryHub.Api package Microsoft.AspNetCore.Authentication.JwtBearer --version 10.0.15
> dotnet add src/LibraryHub.Api package Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore --version 10.0.0
> dotnet add src/LibraryHub.Api package Microsoft.Extensions.Http.Resilience --version 10.0.0
> dotnet add src/LibraryHub.Api package Serilog.AspNetCore --version 11.0.0
> dotnet add src/LibraryHub.Api package Serilog.Sinks.Console --version 6.1.1
> dotnet add src/LibraryHub.Api package Serilog.Sinks.File --version 7.0.0
> dotnet add src/LibraryHub.Api package Scalar.AspNetCore --version 3.2.0
> ```

What each package is for:

| Package | Purpose |
|---|---|
| MediatR | sends a request object to its handler (CQRS) and runs pipeline behaviors |
| FluentValidation | readable validation rules (`RuleFor(x => x.Title).NotEmpty()`) |
| EF Core Sqlite | database access (SQLite file) |
| EF Core Design | lets `dotnet ef` create migrations |
| Identity.Core | `PasswordHasher` (safe password hashing) |
| IdentityModel.JsonWebTokens | creates JWT tokens |
| JwtBearer | validates JWT tokens on incoming requests |
| OpenApi + Scalar | API documentation page (`/scalar`) |
| HealthChecks.EntityFrameworkCore | `/health/ready` database check |
| Http.Resilience | automatic retry/timeout for the HTTP client |
| Serilog | structured logging to console and file |

### Folder structure now

```
LibraryHub/
├── LibraryHub.slnx
├── Directory.Build.props          ← NEW
├── Directory.Packages.props       ← NEW
└── src/ ... (four projects, csproj files updated)
```

### Check

```bash
dotnet restore LibraryHub.slnx
dotnet build LibraryHub.slnx
```

---

## Part 3: Domain project (the business rules)

Folder: `src/LibraryHub.Domain/`. **Rule: this project uses no packages and references no other project.**

Create these folders: `Enums`, `Exceptions`, `Entities`.

```bash
mkdir src/LibraryHub.Domain/Enums src/LibraryHub.Domain/Exceptions src/LibraryHub.Domain/Entities
```

### 3.1 Enums

**`Enums/MembershipType.cs`**: Standard members may hold 3 loans, Premium 5.

```csharp
namespace LibraryHub.Domain.Enums;

public enum MembershipType { Standard, Premium }```

**`Enums/LibraryRole.cs`**: used for login/authorization (a normal member or a librarian).

```csharp
namespace LibraryHub.Domain.Enums;

public enum LibraryRole { Member, Librarian }```

### 3.2 The business-rule exception

**`Exceptions/LibraryRuleException.cs`**: thrown when a rule is broken (no copies left, loan limit reached). Later the Api turns it into HTTP 400.

```csharp
namespace LibraryHub.Domain.Exceptions;

public class LibraryRuleException(string message) : Exception(message);```

### 3.3 Entities
Entities have **private setters and validating constructors**: nobody outside can put them in an invalid state. The empty `private` constructor is only for EF Core.

**`Entities/Author.cs`**

```csharp
using LibraryHub.Domain.Entities;

namespace LibraryHub.Domain.Entities;

public class Author
{
    private readonly List<Book> _books = new();
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public IReadOnlyCollection<Book> Books => _books.AsReadOnly();

    private Author() { }
    public Author(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required.");
        if (name.Length > 150) throw new ArgumentException("Name max 150.");
        Name = name.Trim();
    }
}```

**`Entities/Loan.cs`**: one borrowing event. `Return(...)` records when it came back and the fee.

```csharp
using LibraryHub.Domain.Exceptions;

namespace LibraryHub.Domain.Entities;

// DAY 3 - Return() refuses a second return (LibraryRuleException) as a last line of defence; the Day 4 handler checks first and throws ConflictException (409).
public class Loan
{
    public int Id { get; private set; }
    public int BookId { get; private set; }
    public Book? Book { get; private set; }
    public int MemberId { get; private set; }
    public Member? Member { get; private set; }
    public DateTime BorrowedAtUtc { get; private set; }
    public DateTime DueAtUtc { get; private set; }
    public DateTime? ReturnedAtUtc { get; private set; }
    public decimal Fee { get; private set; }

    private Loan() { }
    public Loan(int bookId, int memberId, DateTime borrowedAtUtc, int loanDays = 14)
    {
        BookId = bookId;
        MemberId = memberId;
        BorrowedAtUtc = borrowedAtUtc;
        DueAtUtc = borrowedAtUtc.AddDays(loanDays);
    }

    public void Return(DateTime nowUtc, decimal fee = 0)
    {
        if (ReturnedAtUtc != null) throw new LibraryRuleException("Loan already returned.");
        ReturnedAtUtc = nowUtc;
        Fee = fee;
    }
}```

**`Entities/Book.cs`**: the most important file. `Lend(...)` contains the three rules: copy available, member under their limit, member does not already have this book. `AvailableCopies` is calculated, not stored.

```csharp
using LibraryHub.Domain.Enums;
using LibraryHub.Domain.Exceptions;

namespace LibraryHub.Domain.Entities;

// DAY 3 - rich domain entity: private setters + validating constructor, so a Book can never be in an invalid state. Rules live here, not in services.
public class Book
{
    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Isbn { get; private set; } = string.Empty;
    public int PublishedYear { get; private set; }
    public int AuthorId { get; private set; }
    public Author? Author { get; private set; }
    public int TotalCopies { get; private set; }
    // DAY 3 - private list + read-only view (see Member).
    private readonly List<Loan> _loans = new();
    public IReadOnlyCollection<Loan> Loans => _loans.AsReadOnly();
    public int AvailableCopies => TotalCopies - _loans.Count(l => l.ReturnedAtUtc == null);

    private Book() { }
    public Book(string title, string isbn, int publishedYear, int authorId, int totalCopies)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title required.");
        if (string.IsNullOrWhiteSpace(isbn)) throw new ArgumentException("Isbn required.");
        if (totalCopies < 1) throw new ArgumentOutOfRangeException(nameof(totalCopies));
        Title = title.Trim();
        Isbn = isbn.Trim();
        PublishedYear = publishedYear;
        AuthorId = authorId;
        TotalCopies = totalCopies;
    }

    // DAY 4 - added for UpdateBook: the entity stays in control of its own data (no public setters).
    public void Update(string title, int authorId, int publishedYear, int totalCopies)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title required.");
        var active = _loans.Count(l => l.ReturnedAtUtc == null);
        if (totalCopies < active)
            throw new LibraryRuleException($"Cannot reduce copies below the {active} currently on loan.");
        Title = title.Trim();
        AuthorId = authorId;
        PublishedYear = publishedYear;
        TotalCopies = totalCopies;
    }

    // DAY 3/4 - the business rules (no copy left, member limit, same book twice) live in the entity, so they cannot be bypassed by any caller.
    // They throw LibraryRuleException -> GlobalExceptionHandler turns it into 400 "Business rule violated". Days (Day 4) is passed in, default 14.
    public Loan Lend(Member member, DateTime nowUtc, int loanDays = 14)
    {
        if (AvailableCopies <= 0) throw new LibraryRuleException("No copies available.");
        if (!member.CanBorrowMore) throw new LibraryRuleException("Member at loan limit.");
        if (member.HasActiveLoanFor(Id)) throw new LibraryRuleException("Member already has this book.");
        var loan = new Loan(Id, member.Id, nowUtc, loanDays);
        _loans.Add(loan);
        member.AddLoan(loan);
        return loan;
    }
}```

**`Entities/Member.cs`**: holds the loan limit rule (`CanBorrowMore`) and the login data (`PasswordHash`, `Role`). Only the **hash** of the password is ever stored.

```csharp
using LibraryHub.Domain.Enums;

namespace LibraryHub.Domain.Entities;

// DAY 3 - Standard = 3 and Premium = 5 active loans is decided here (CanBorrowMore). It is a domain rule, so it is NOT a FluentValidation rule (Day 4).
public class Member
{
    // DAY 3 - private list + read-only view: outside code cannot add/remove loans directly, it must go through Book.Lend. EF finds the "_loans" backing field by convention.
    private readonly List<Loan> _loans = new();

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public MembershipType Membership { get; private set; }

    // DAY 3 (R7) - authentication data. Only the HASH is stored, never the password itself.
    public string PasswordHash { get; private set; } = string.Empty;
    public LibraryRole Role { get; private set; } = LibraryRole.Member;

    public IReadOnlyCollection<Loan> Loans => _loans.AsReadOnly();
    public int ActiveLoanCount => _loans.Count(l => l.ReturnedAtUtc == null);
    public bool CanBorrowMore => ActiveLoanCount < (Membership == MembershipType.Premium ? 5 : 3);
    public bool HasActiveLoanFor(int bookId) => _loans.Any(l => l.ReturnedAtUtc == null && l.BookId == bookId);

    private Member() { }
    public Member(string name, string email, MembershipType membership, LibraryRole role = LibraryRole.Member)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required.");
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email required.");
        Name = name.Trim();
        Email = email.Trim().ToLowerInvariant();
        Membership = membership;
        Role = role;
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash required.");
        PasswordHash = passwordHash;
    }

    internal void AddLoan(Loan loan) => _loans.Add(loan);
}
```

### Folder structure now

```
src/LibraryHub.Domain/
├── LibraryHub.Domain.csproj
├── Enums/        MembershipType.cs, LibraryRole.cs
├── Exceptions/   LibraryRuleException.cs
└── Entities/     Author.cs, Book.cs, Loan.cs, Member.cs
```

### Check
```bash
dotnet build src/LibraryHub.Domain
```

---

## Part 4: Application project (the use cases)

Folder: `src/LibraryHub.Application/`. It knows the Domain, but **not** EF Core, SQLite or ASP.NET. It only defines *interfaces* for the things it needs.

Create the folders:

```bash
cd src/LibraryHub.Application
mkdir -p Abstractions/Persistence Dtos Mappings Common/Behaviors Common/Exceptions Common/LateFees
mkdir -p Features/Books/CreateBook Features/Books/GetBookById Features/Books/GetBooks Features/Books/UpdateBook Features/Books/DeleteBook Features/Books/GetBookCatalog
mkdir -p Features/Members/CreateMember Features/Members/GetMembers
mkdir -p Features/Loans/BorrowBook Features/Loans/ReturnBook Features/Loans/GetActiveLoans Features/Loans/GetLoanById Features/Loans/GetLoans
mkdir -p Features/Authors/GetAuthors Features/Authors/GetAuthorById Features/Auth/Login Features/Auth/Register
cd ../..
```
(PowerShell: `mkdir` creates nested folders too; run one `mkdir` per path, without `-p`.)

### 4.1 Interfaces the Application needs (`Abstractions/`)
Why interfaces here: Application says "I need something that can find a book by ISBN" and Infrastructure provides it. This is *dependency inversion*.

**`Abstractions/Persistence/IRepository.cs`**: generic add/get/remove.

```csharp
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions.Persistence;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default);
    void Add(T entity);
    void Remove(T entity);
}```

**`Abstractions/Persistence/IBookRepository.cs`**

```csharp
using LibraryHub.Application.Dtos;
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions.Persistence;

public interface IBookRepository : IRepository<Book>
{
    Task<Book?> GetWithLoansAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> IsbnExistsAsync(string isbn, CancellationToken cancellationToken = default);
    Task<List<BookDto>> SearchAsync(string? title, int? authorId, CancellationToken cancellationToken = default);
}```

**`Abstractions/Persistence/IMemberRepository.cs`**

```csharp
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions.Persistence;

public interface IMemberRepository : IRepository<Member>
{
    Task<Member?> GetWithActiveLoansAsync(int id, CancellationToken cancellationToken = default);
    Task<Member?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
}```

**`Abstractions/Persistence/ILoanRepository.cs`**

```csharp
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions.Persistence;

public interface ILoanRepository : IRepository<Loan>
{
    Task<Loan?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<List<Loan>> GetActiveByMemberAsync(int memberId, CancellationToken cancellationToken = default);
    // DAY 2 (R5) - filter loans by member and/or overdue (filtering happens in SQL).
    Task<List<Loan>> SearchAsync(int? memberId, bool overdueOnly, DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<bool> HasActiveLoanForBookAsync(int memberId, int bookId, CancellationToken cancellationToken = default);
}```

**`Abstractions/Persistence/IUnitOfWork.cs`**: "save everything at once" plus transactions. `ITransaction` keeps EF Core types out of Application.

```csharp
namespace LibraryHub.Application.Abstractions.Persistence;

public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<ITransaction> BeginTransactionAsync(CancellationToken ct);
}
```

**`Abstractions/IBookCatalogClient.cs`**: contract for the external book catalogue (stretch feature).

```csharp
namespace LibraryHub.Application.Abstractions;

public record CatalogInfo(string Isbn, string? Publisher, int? Pages);

public interface IBookCatalogClient
{
    /// <summary>Returns null when the catalogue does not know the ISBN (404).</summary>
    Task<CatalogInfo?> GetByIsbnAsync(string isbn, CancellationToken ct);
}
```

**`Abstractions/IAuthServices.cs`**: password hashing and token creation contracts.

```csharp
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions;

// DAY 3 (R7) - Application only knows these small interfaces; Infrastructure implements them with ASP.NET Identity's hasher and JWT.
public interface IPasswordHasher
{
    string Hash(Member member, string password);
    bool Verify(Member member, string password);
}

public record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenGenerator
{
    AccessToken Generate(Member member);
}
```

### 4.2 DTOs and mapping
A **DTO** is the shape of data sent to the client. We never return entities (that would leak internals).

**`Dtos/Responses.cs`**

```csharp
namespace LibraryHub.Application.Dtos;

public record BookDto(int Id, string Title, string Isbn, int AuthorId, string AuthorName, int PublishedYear, int TotalCopies, int AvailableCopies);

public record AuthorDto(int Id, string Name);

public record MemberDto(int Id, string Name, string Membership);

public record LoanDto(int Id, int BookId, string BookTitle, int MemberId, string MemberName,
    DateTime BorrowedAtUtc, DateTime DueAtUtc, DateTime? ReturnedAtUtc, decimal? Fee, bool IsOverdue);

public record PagedResponse<T>(List<T> Items, int Page, int PageSize, int TotalCount);

// DAY 4 - Login result: the JWT and when it expires.
public record LoginResponse(string Token, DateTime ExpiresAtUtc);```

**`Mappings/EntityMappings.cs`**: converts entity → DTO.

```csharp
using LibraryHub.Application.Dtos;
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Mappings;

public static class EntityMappings
{
    public static BookDto ToDto(this Book book)
    {
        var activeLoans = book.Loans.Count(l => l.ReturnedAtUtc == null);
        return new BookDto(
            book.Id,
            book.Title,
            book.Isbn,
            book.AuthorId,
            book.Author?.Name ?? "Unknown",
            book.PublishedYear,
            book.TotalCopies,
            book.TotalCopies - activeLoans);
    }

    public static AuthorDto ToDto(this Author author)
        => new(author.Id, author.Name);

    public static MemberDto ToDto(this Member member)
        => new(member.Id, member.Name, member.Membership.ToString());

    public static LoanDto ToDto(this Loan loan)
    {
        return new LoanDto(
            loan.Id,
            loan.BookId,
            loan.Book?.Title ?? "Unknown",
            loan.MemberId,
            loan.Member?.Name ?? "Unknown",
            loan.BorrowedAtUtc,
            loan.DueAtUtc,
            loan.ReturnedAtUtc,
            loan.Fee,
            loan.ReturnedAtUtc == null && loan.DueAtUtc < DateTime.UtcNow);
    }
}```

### 4.3 Application exceptions

**`Common/Exceptions/Exceptions.cs`**: handlers throw these; the Api maps them to 404 / 409 / 401.

```csharp
namespace LibraryHub.Application.Common.Exceptions;

// DAY 4 - these live in Application (moved from Api) so handlers can throw them; GlobalExceptionHandler maps them: NotFound -> 404, Conflict -> 409, Unauthorized -> 401.
public class NotFoundException(string message) : Exception(message);

public class ConflictException(string message) : Exception(message);

public class UnauthorizedException(string message) : Exception(message);
```

### 4.4 Pipeline behaviors
MediatR runs these around every request, in the order registered. They contain code you would otherwise repeat in every handler.

**`Common/Behaviors/ITransactionalCommand.cs`**: a marker meaning "this request changes data".

```csharp
namespace LibraryHub.Application.Common.Behaviors;

/// <summary>Marker: the command changes data and must run inside a transaction.</summary>
// DAY 4 - marker interface: "this request changes data". The TransactionBehavior only applies to requests that carry it.
public interface ITransactionalCommand;
```

**`Common/Behaviors/LoggingBehavior.cs`**: logs `Handling X` and `Handled X in N ms`.

```csharp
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
```

**`Common/Behaviors/ValidationBehavior.cs`**: runs all validators; throws one `ValidationException` with every error.

```csharp
using FluentValidation;
using MediatR;

namespace LibraryHub.Application.Common.Behaviors;

// DAY 4 - runs all FluentValidation validators for the request; one ValidationException with ALL failures -> 400 with an errors dictionary. Handlers can assume valid input.
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, ct)));
            var failures = results.SelectMany(r => r.Errors).Where(f => f is not null).ToList();
            if (failures.Count > 0)
                throw new ValidationException(failures);
        }
        return await next(ct);
    }
}
```

**`Common/Behaviors/TransactionBehavior.cs`**: begin transaction → run handler → save → commit. If the handler throws, nothing is committed.

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using MediatR;

namespace LibraryHub.Application.Common.Behaviors;

// DAY 4 - only for ITransactionalCommand (the where-constraint means queries never get a transaction). Begin -> handler -> SaveChanges -> Commit.
// If the handler throws, the transaction is disposed without Commit = rollback, so nothing is half-saved.
public sealed class TransactionBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull, ITransactionalCommand
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        await using var tx = await unitOfWork.BeginTransactionAsync(ct);
        var response = await next(ct);      // if this throws, tx is disposed without commit => rollback
        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return response;
    }
}
```

### 4.5 Late-fee policies

**`Common/LateFees/LateFeePolicies.cs`**: two implementations of one interface (Standard 1.00/day, Premium 0.50/day), picked by key.

```csharp
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Common.LateFees;

// DAY 1 - strategy pattern: two implementations of one interface, picked by name ("keyed services") according to the member's membership.
// They are stateless, so they are registered as keyed SINGLETONS in AddApplication().
public interface ILateFeePolicy
{
    decimal Calculate(Loan loan, DateTime returnedAtUtc);
}

public abstract class PerDayLateFeePolicy : ILateFeePolicy
{
    protected abstract decimal FeePerDay { get; }

    public decimal Calculate(Loan loan, DateTime returnedAtUtc)
    {
        if (returnedAtUtc <= loan.DueAtUtc) return 0m;
        var daysOverdue = (int)Math.Ceiling((returnedAtUtc - loan.DueAtUtc).TotalDays);
        return daysOverdue * FeePerDay;
    }
}

public sealed class StandardLateFeePolicy : PerDayLateFeePolicy
{
    protected override decimal FeePerDay => 1.00m;
}

public sealed class PremiumLateFeePolicy : PerDayLateFeePolicy
{
    protected override decimal FeePerDay => 0.50m;
}

public static class LateFeePolicyKeys
{
    public const string Standard = "standard";
    public const string Premium = "premium";
}
```

### 4.6 Features (one folder per use case)
Each file holds the **request** (a record), the **handler** (does the work) and, where needed, the **validator** (checks the input). Rule of thumb:
- *Command* = changes data, implements `ITransactionalCommand`.
- *Query* = only reads.
- *Validator* = checks the request shape. *Business rules* stay in the Domain.

**Books**

`Features/Books/CreateBook/CreateBookCommand.cs`

```csharp
using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Domain.Entities;
using MediatR;

namespace LibraryHub.Application.Features.Books.CreateBook;

public record CreateBookCommand(string Title, string Isbn, int AuthorId, int PublishedYear, int TotalCopies)
    : IRequest<BookDto>, ITransactionalCommand;

public sealed class CreateBookCommandHandler(
    IBookRepository books,
    IRepository<Author> authors,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateBookCommand, BookDto>
{
    public async Task<BookDto> Handle(CreateBookCommand request, CancellationToken ct)
    {
        var author = await authors.GetByIdAsync(request.AuthorId, ct)
            ?? throw new NotFoundException($"Author {request.AuthorId} not found.");

        var book = new Book(request.Title, request.Isbn, request.PublishedYear, author.Id, request.TotalCopies);
        books.Add(book);
        // DAY 4 - the handler saves once so the database generates the real Id for the response; TransactionBehavior then saves again (no-op) and commits.
        await unitOfWork.SaveChangesAsync(ct); // generates the real Id; commit happens in TransactionBehavior

        return new BookDto(book.Id, book.Title, book.Isbn, book.AuthorId, author.Name,
            book.PublishedYear, book.TotalCopies, book.TotalCopies);
    }
}

// DAY 4 - validator = input shape/format rules + the ISBN uniqueness check (MustAsync). Cascade.Stop avoids hitting the DB when the format is already wrong.
// TimeProvider (not DateTime.Now) so the "current year" rule can be tested with a fake clock.
public sealed class CreateBookCommandValidator : AbstractValidator<CreateBookCommand>
{
    public CreateBookCommandValidator(IBookRepository books, TimeProvider timeProvider)
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);

        RuleFor(x => x.Isbn)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Matches(@"^\d{13}$").WithMessage("ISBN must be exactly 13 digits.")
            .MustAsync(async (isbn, ct) => !await books.IsbnExistsAsync(isbn, ct))
            .WithMessage("A book with this ISBN already exists.");

        RuleFor(x => x.AuthorId).GreaterThan(0);
        RuleFor(x => x.TotalCopies).InclusiveBetween(1, 50);
        RuleFor(x => x.PublishedYear).InclusiveBetween(1450, timeProvider.GetUtcNow().Year);
    }
}
```

`Features/Books/GetBookById/GetBookByIdQuery.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Books.GetBookById;

public record GetBookByIdQuery(int Id) : IRequest<BookDto>;

public sealed class GetBookByIdQueryHandler(IBookRepository books) : IRequestHandler<GetBookByIdQuery, BookDto>
{
    public async Task<BookDto> Handle(GetBookByIdQuery request, CancellationToken ct)
    {
        var book = await books.GetWithLoansAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");
        return book.ToDto();
    }
}
```

`Features/Books/GetBooks/GetBooksQuery.cs`: search, filter, sort (allow-list), paging.

```csharp
using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using MediatR;

namespace LibraryHub.Application.Features.Books.GetBooks;

public record GetBooksQuery(string? Search = null, int? AuthorId = null, bool AvailableOnly = false, int Page = 1, int PageSize = 10, string? Sort = null)
    : IRequest<PagedResponse<BookDto>>;

public sealed class GetBooksQueryHandler(IBookRepository books) : IRequestHandler<GetBooksQuery, PagedResponse<BookDto>>
{
    public async Task<PagedResponse<BookDto>> Handle(GetBooksQuery request, CancellationToken ct)
    {
        var all = await books.SearchAsync(request.Search, request.AuthorId, ct);
        if (request.AvailableOnly) all = all.Where(b => b.AvailableCopies > 0).ToList();

        // DAY 2 (R4) - sort is an ALLOW-LIST: only these four values are understood, anything else falls back to Id.
        // The client never chooses a property name, so there is nothing to inject and nothing to crash on.
        IEnumerable<BookDto> sorted = request.Sort?.ToLowerInvariant() switch
        {
            "title" => all.OrderBy(b => b.Title),
            "-title" => all.OrderByDescending(b => b.Title),
            "year" => all.OrderBy(b => b.PublishedYear),
            "-year" => all.OrderByDescending(b => b.PublishedYear),
            _ => all.OrderBy(b => b.Id)
        };

        // Order -> THEN page; TotalCount is taken before paging.
        var items = sorted
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();
        return new PagedResponse<BookDto>(items, request.Page, request.PageSize, all.Count);
    }
}

public sealed class GetBooksQueryValidator : AbstractValidator<GetBooksQuery>
{
    public GetBooksQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
    }
}
```

`Features/Books/UpdateBook/UpdateBookCommand.cs`

```csharp
using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using MediatR;

namespace LibraryHub.Application.Features.Books.UpdateBook;

public record UpdateBookCommand(int Id, string Title, int AuthorId, int PublishedYear, int TotalCopies)
    : IRequest<BookDto>, ITransactionalCommand;

public sealed class UpdateBookCommandHandler(IBookRepository books, IRepository<Author> authors)
    : IRequestHandler<UpdateBookCommand, BookDto>
{
    public async Task<BookDto> Handle(UpdateBookCommand request, CancellationToken ct)
    {
        var book = await books.GetWithLoansAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");
        var author = await authors.GetByIdAsync(request.AuthorId, ct)
            ?? throw new NotFoundException($"Author {request.AuthorId} not found.");

        book.Update(request.Title, author.Id, request.PublishedYear, request.TotalCopies);
        var dto = book.ToDto();
        return dto with { AuthorName = author.Name };
    }
}

public sealed class UpdateBookCommandValidator : AbstractValidator<UpdateBookCommand>
{
    public UpdateBookCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AuthorId).GreaterThan(0);
        RuleFor(x => x.TotalCopies).InclusiveBetween(1, 50);
        RuleFor(x => x.PublishedYear).InclusiveBetween(1450, timeProvider.GetUtcNow().Year);
    }
}
```

`Features/Books/DeleteBook/DeleteBookCommand.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using MediatR;

namespace LibraryHub.Application.Features.Books.DeleteBook;

public record DeleteBookCommand(int Id) : IRequest, ITransactionalCommand;

public sealed class DeleteBookCommandHandler(IBookRepository books) : IRequestHandler<DeleteBookCommand>
{
    public async Task Handle(DeleteBookCommand request, CancellationToken ct)
    {
        var book = await books.GetWithLoansAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");
        if (book.Loans.Any(l => l.ReturnedAtUtc == null))
            throw new ConflictException("Book has active loans and cannot be deleted.");
        books.Remove(book);
    }
}
```

`Features/Books/GetBookCatalog/GetBookCatalogQuery.cs`

```csharp
using LibraryHub.Application.Abstractions;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using MediatR;

namespace LibraryHub.Application.Features.Books.GetBookCatalog;

public record GetBookCatalogQuery(int Id) : IRequest<CatalogInfo>;

public sealed class GetBookCatalogQueryHandler(IBookRepository books, IBookCatalogClient catalog)
    : IRequestHandler<GetBookCatalogQuery, CatalogInfo>
{
    public async Task<CatalogInfo> Handle(GetBookCatalogQuery request, CancellationToken ct)
    {
        var book = await books.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");
        return await catalog.GetByIsbnAsync(book.Isbn, ct)
            ?? throw new NotFoundException($"No catalogue entry for ISBN {book.Isbn}.");
    }
}
```

**Members**

`Features/Members/CreateMember/CreateMemberCommand.cs`

```csharp
using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using LibraryHub.Domain.Enums;
using MediatR;

namespace LibraryHub.Application.Features.Members.CreateMember;

public record CreateMemberCommand(string Name, string Email, MembershipType Membership)
    : IRequest<MemberDto>, ITransactionalCommand;

public sealed class CreateMemberCommandHandler(IMemberRepository members, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateMemberCommand, MemberDto>
{
    public async Task<MemberDto> Handle(CreateMemberCommand request, CancellationToken ct)
    {
        if (await members.EmailExistsAsync(request.Email, ct))
            throw new ConflictException($"A member with email {request.Email} already exists.");

        var member = new Member(request.Name, request.Email, request.Membership);
        members.Add(member);
        await unitOfWork.SaveChangesAsync(ct);
        return member.ToDto();
    }
}

public sealed class CreateMemberCommandValidator : AbstractValidator<CreateMemberCommand>
{
    public CreateMemberCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Membership).IsInEnum();
    }
}
```

`Features/Members/GetMembers/GetMembersQuery.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Members.GetMembers;

public record GetMembersQuery : IRequest<List<MemberDto>>;

public sealed class GetMembersQueryHandler(IMemberRepository members) : IRequestHandler<GetMembersQuery, List<MemberDto>>
{
    public async Task<List<MemberDto>> Handle(GetMembersQuery request, CancellationToken ct)
        => (await members.GetAllAsync(ct)).Select(m => m.ToDto()).ToList();
}
```

**Loans**

`Features/Loans/BorrowBook/BorrowBookCommand.cs`: the main use case. Notice it just calls `book.Lend(...)`; the rules are in the Domain.

```csharp
using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Loans.BorrowBook;

// DAY 4 - Days is nullable: not sent = default 14; the validator only checks it when provided (.When).
public record BorrowBookCommand(int BookId, int MemberId, int? Days = null)
    : IRequest<LoanDto>, ITransactionalCommand;

public sealed class BorrowBookCommandHandler(
    ILoanRepository loans,
    IBookRepository books,
    IMemberRepository members,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<BorrowBookCommand, LoanDto>
{
    public async Task<LoanDto> Handle(BorrowBookCommand request, CancellationToken ct)
    {
        var book = await books.GetWithLoansAsync(request.BookId, ct)
            ?? throw new NotFoundException($"Book {request.BookId} not found.");
        var member = await members.GetWithActiveLoansAsync(request.MemberId, ct)
            ?? throw new NotFoundException($"Member {request.MemberId} not found.");

        var loan = book.Lend(member, timeProvider.GetUtcNow().UtcDateTime, request.Days ?? 14);
        loans.Add(loan);
        await unitOfWork.SaveChangesAsync(ct);

        var withDetails = await loans.GetByIdWithDetailsAsync(loan.Id, ct) ?? loan;
        return withDetails.ToDto();
    }
}

// DAY 4 - only checks the request itself. "No copies", "3/5 loans" and "already has this book" stay in the domain (Book.Lend) because they depend on current data and must always hold.
public sealed class BorrowBookCommandValidator : AbstractValidator<BorrowBookCommand>
{
    public BorrowBookCommandValidator()
    {
        RuleFor(x => x.BookId).GreaterThan(0);
        RuleFor(x => x.MemberId).GreaterThan(0);
        RuleFor(x => x.Days).InclusiveBetween(1, 30).When(x => x.Days.HasValue);
    }
}
```

`Features/Loans/ReturnBook/ReturnBookCommand.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Common.LateFees;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryHub.Application.Features.Loans.ReturnBook;

public record ReturnBookCommand(int LoanId) : IRequest<LoanDto>, ITransactionalCommand;

// DAY 4 - "already returned" is a CONFLICT with the current state of the loan -> ConflictException -> 409 (not a rule of the book itself).
// DAY 1 - the fee comes from the keyed late-fee policy that matches the member's membership.
public sealed class ReturnBookCommandHandler(
    ILoanRepository loans,
    TimeProvider timeProvider,
    [FromKeyedServices(LateFeePolicyKeys.Standard)] ILateFeePolicy standardFees,
    [FromKeyedServices(LateFeePolicyKeys.Premium)] ILateFeePolicy premiumFees)
    : IRequestHandler<ReturnBookCommand, LoanDto>
{
    public async Task<LoanDto> Handle(ReturnBookCommand request, CancellationToken ct)
    {
        var loan = await loans.GetByIdWithDetailsAsync(request.LoanId, ct)
            ?? throw new NotFoundException($"Loan {request.LoanId} not found.");
        if (loan.ReturnedAtUtc != null)
            throw new ConflictException($"Loan {request.LoanId} has already been returned.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var policy = loan.Member?.Membership == MembershipType.Premium ? premiumFees : standardFees;
        loan.Return(now, policy.Calculate(loan, now));
        return loan.ToDto();
    }
}
```

`Features/Loans/GetActiveLoans/GetActiveLoansQuery.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Loans.GetActiveLoans;

public record GetActiveLoansQuery(int MemberId) : IRequest<List<LoanDto>>;

public sealed class GetActiveLoansQueryHandler(ILoanRepository loans) : IRequestHandler<GetActiveLoansQuery, List<LoanDto>>
{
    public async Task<List<LoanDto>> Handle(GetActiveLoansQuery request, CancellationToken ct)
        => (await loans.GetActiveByMemberAsync(request.MemberId, ct)).Select(l => l.ToDto()).ToList();
}
```

`Features/Loans/GetLoanById/GetLoanByIdQuery.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Loans.GetLoanById;

public record GetLoanByIdQuery(int Id) : IRequest<LoanDto>;

public sealed class GetLoanByIdQueryHandler(ILoanRepository loans) : IRequestHandler<GetLoanByIdQuery, LoanDto>
{
    public async Task<LoanDto> Handle(GetLoanByIdQuery request, CancellationToken ct)
        => (await loans.GetByIdWithDetailsAsync(request.Id, ct)
            ?? throw new NotFoundException($"Loan {request.Id} not found.")).ToDto();
}
```

`Features/Loans/GetLoans/GetLoansQuery.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Loans.GetLoans;

// DAY 2 (R5) - GET /api/loans?memberId=&overdueOnly=
public record GetLoansQuery(int? MemberId = null, bool OverdueOnly = false) : IRequest<List<LoanDto>>;

public sealed class GetLoansQueryHandler(ILoanRepository loans, TimeProvider timeProvider)
    : IRequestHandler<GetLoansQuery, List<LoanDto>>
{
    public async Task<List<LoanDto>> Handle(GetLoansQuery request, CancellationToken ct)
    {
        var found = await loans.SearchAsync(request.MemberId, request.OverdueOnly, timeProvider.GetUtcNow().UtcDateTime, ct);
        return found.Select(l => l.ToDto()).ToList();
    }
}
```

**Authors**

`Features/Authors/GetAuthors/GetAuthorsQuery.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using MediatR;

namespace LibraryHub.Application.Features.Authors.GetAuthors;

public record GetAuthorsQuery : IRequest<List<AuthorDto>>;

public sealed class GetAuthorsQueryHandler(IRepository<Author> authors) : IRequestHandler<GetAuthorsQuery, List<AuthorDto>>
{
    public async Task<List<AuthorDto>> Handle(GetAuthorsQuery request, CancellationToken ct)
        => (await authors.GetAllAsync(ct)).Select(a => a.ToDto()).ToList();
}
```

`Features/Authors/GetAuthorById/GetAuthorByIdQuery.cs`

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using MediatR;

namespace LibraryHub.Application.Features.Authors.GetAuthorById;

public record GetAuthorByIdQuery(int Id) : IRequest<AuthorDto>;

public sealed class GetAuthorByIdQueryHandler(IRepository<Author> authors) : IRequestHandler<GetAuthorByIdQuery, AuthorDto>
{
    public async Task<AuthorDto> Handle(GetAuthorByIdQuery request, CancellationToken ct)
        => (await authors.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException($"Author {request.Id} not found.")).ToDto();
}
```

**Auth**

`Features/Auth/Login/LoginCommand.cs`: same 401 message for unknown email and wrong password.

```csharp
using FluentValidation;
using LibraryHub.Application.Abstractions;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using MediatR;

namespace LibraryHub.Application.Features.Auth.Login;

// DAY 4 - Login is a command (it "does" something) but NOT an ITransactionalCommand: it changes no data, so no transaction is needed.
public record LoginCommand(string Email, string Password) : IRequest<LoginResponse>;

public sealed class LoginCommandHandler(IMemberRepository members, IPasswordHasher hasher, ITokenGenerator tokens)
    : IRequestHandler<LoginCommand, LoginResponse>
{
    // DAY 3/4 - the SAME message for "unknown email" and "wrong password": the caller must not be able to find out which emails are registered.
    private const string InvalidCredentials = "Invalid email or password.";

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken ct)
    {
        var member = await members.GetByEmailAsync(request.Email, ct)
            ?? throw new UnauthorizedException(InvalidCredentials);

        if (!hasher.Verify(member, request.Password))
            throw new UnauthorizedException(InvalidCredentials);

        var token = tokens.Generate(member);
        return new LoginResponse(token.Token, token.ExpiresAtUtc);
    }
}

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}
```

`Features/Auth/Register/RegisterCommand.cs`: new accounts are always Standard members.

```csharp
using FluentValidation;
using LibraryHub.Application.Abstractions;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using LibraryHub.Domain.Enums;
using MediatR;

namespace LibraryHub.Application.Features.Auth.Register;

public record RegisterCommand(string Name, string Email, string Password)
    : IRequest<MemberDto>, ITransactionalCommand;

public sealed class RegisterCommandHandler(IMemberRepository members, IPasswordHasher hasher, IUnitOfWork unitOfWork)
    : IRequestHandler<RegisterCommand, MemberDto>
{
    public async Task<MemberDto> Handle(RegisterCommand request, CancellationToken ct)
    {
        if (await members.EmailExistsAsync(request.Email, ct))
            throw new ConflictException($"A member with email {request.Email} already exists.");

        // DAY 3 (R7) - self-registration ALWAYS creates a Standard Member. A caller can never choose to be a Librarian.
        var member = new Member(request.Name, request.Email, MembershipType.Standard, LibraryRole.Member);
        member.SetPasswordHash(hasher.Hash(member, request.Password));
        members.Add(member);
        await unitOfWork.SaveChangesAsync(ct);
        return member.ToDto();
    }
}

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(100);
    }
}
```

### 4.7 Wiring it up

**`DependencyInjection.cs`**: one method, `AddApplication()`, that registers MediatR, the three behaviors **in this order (Logging → Validation → Transaction)**, the validators and the keyed late-fee policies. Called from `Program.cs`.

```csharp
using FluentValidation;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.LateFees;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryHub.Application;

// DAY 4 - the one place where MediatR, the behaviors and the validators are wired up. Called from Program.cs.
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            // DAY 4 - Order matters (first registered = outermost): Logging sees everything, including failures; Validation rejects bad input BEFORE a database transaction is opened;
            // Transaction wraps only the handler. Registering them in another order would open transactions for invalid requests or hide validation time from the log.
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            cfg.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });
        // DAY 1 - keyed singletons: two implementations of ILateFeePolicy chosen by key.
        services.AddKeyedSingleton<ILateFeePolicy, StandardLateFeePolicy>(LateFeePolicyKeys.Standard);
        services.AddKeyedSingleton<ILateFeePolicy, PremiumLateFeePolicy>(LateFeePolicyKeys.Premium);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
```

### Folder structure now

```
src/LibraryHub.Application/
├── LibraryHub.Application.csproj
├── DependencyInjection.cs
├── Abstractions/
│   ├── IBookCatalogClient.cs
│   ├── IAuthServices.cs
│   └── Persistence/  IRepository, IBookRepository, IMemberRepository, ILoanRepository, IUnitOfWork
├── Dtos/             Responses.cs
├── Mappings/         EntityMappings.cs
├── Common/
│   ├── Behaviors/    ITransactionalCommand, LoggingBehavior, ValidationBehavior, TransactionBehavior
│   ├── Exceptions/   Exceptions.cs
│   └── LateFees/     LateFeePolicies.cs
└── Features/
    ├── Books/    CreateBook, GetBookById, GetBooks, UpdateBook, DeleteBook, GetBookCatalog
    ├── Members/  CreateMember, GetMembers
    ├── Loans/    BorrowBook, ReturnBook, GetActiveLoans, GetLoanById, GetLoans
    ├── Authors/  GetAuthors, GetAuthorById
    └── Auth/     Login, Register
```

### Check
```bash
dotnet build src/LibraryHub.Application
```

---

## Part 5: Infrastructure project (database, login, HTTP client)

Folder: `src/LibraryHub.Infrastructure/`. Implements the interfaces from Application using EF Core and other libraries.

```bash
cd src/LibraryHub.Infrastructure
mkdir -p Persistence/Configurations Persistence/Repositories Authentication Catalog Extensions
cd ../..
```

### 5.1 The database context

**`Persistence/LibraryDbContext.cs`**: the EF Core door to the database. It also **is** the unit of work (`IUnitOfWork`): `SaveChangesAsync` writes everything in one go, and `BeginTransactionAsync` wraps the EF transaction.

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LibraryHub.Infrastructure.Persistence;

// DAY 3 - the DbContext IS the unit of work: SaveChangesAsync writes all tracked changes in one go.
// DAY 4 - BeginTransactionAsync wraps EF's transaction in the Application-level ITransaction so Application never references EF Core.
public class LibraryDbContext : DbContext, IUnitOfWork
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Author> Authors { get; set; }
    public DbSet<Book> Books { get; set; }
    public DbSet<Member> Members { get; set; }
    public DbSet<Loan> Loans { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LibraryDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return base.SaveChangesAsync(cancellationToken);
    }

    public async Task<ITransaction> BeginTransactionAsync(CancellationToken ct)
        => new EfTransaction(await Database.BeginTransactionAsync(ct));

    private sealed class EfTransaction(IDbContextTransaction inner) : ITransaction
    {
        public Task CommitAsync(CancellationToken ct) => inner.CommitAsync(ct);
        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
```

### 5.2 Entity configurations
One class per entity describes the table: required fields, max lengths, **unique indexes** (ISBN, email), enums stored as text, which properties to ignore (calculated ones), and the delete behaviours. It keeps database details out of the Domain.

**`Persistence/Configurations/AuthorConfiguration.cs`**

```csharp
using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryHub.Infrastructure.Persistence.Configurations;

// DAY 3 - one IEntityTypeConfiguration per entity keeps the Fluent API out of the entity classes (Domain stays free of EF attributes). Loaded by ApplyConfigurationsFromAssembly in LibraryDbContext.
public class AuthorConfiguration : IEntityTypeConfiguration<Author>
{
    public void Configure(EntityTypeBuilder<Author> builder)
    {
        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(150);
    }
}
```

**`Persistence/Configurations/BookConfiguration.cs`**

```csharp
using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryHub.Infrastructure.Persistence.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.Property(b => b.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.Isbn)
            .IsRequired()
            .HasMaxLength(13);

        // DAY 3 - unique index = the database itself guarantees no duplicate ISBN, even if two requests race past the validator.
        builder.HasIndex(b => b.Isbn).IsUnique();

        // DAY 3 - AvailableCopies is calculated from the loans, so it must NOT be a column (it would get out of date).
        builder.Ignore(b => b.AvailableCopies);

        builder.HasOne(b => b.Author)
            .WithMany(a => a.Books)
            .HasForeignKey(b => b.AuthorId)
            // DAY 3 - deleting an author deletes their books (books make no sense without an author).
            .OnDelete(DeleteBehavior.Cascade);
    }
}```

**`Persistence/Configurations/LoanConfiguration.cs`**

```csharp
using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryHub.Infrastructure.Persistence.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.Property(l => l.BorrowedAtUtc).IsRequired();
        builder.Property(l => l.DueAtUtc).IsRequired();
        builder.Property(l => l.Fee).IsRequired();

        builder.HasOne(l => l.Book)
            .WithMany(b => b.Loans)
            .HasForeignKey(l => l.BookId)
            // DAY 3 - Restrict: a book/member that has loans cannot be deleted, so loan history is never lost by accident.
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Member)
            .WithMany(m => m.Loans)
            .HasForeignKey(l => l.MemberId)
            // DAY 3 - Restrict: a book/member that has loans cannot be deleted, so loan history is never lost by accident.
            .OnDelete(DeleteBehavior.Restrict);
    }
}```

**`Persistence/Configurations/MemberConfiguration.cs`**

```csharp
using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryHub.Infrastructure.Persistence.Configurations;

public class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.Property(m => m.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(m => m.Email)
            .IsRequired()
            .HasMaxLength(200);

        // DAY 3 - email is the member identity (later used for login), so it must be unique.
        builder.HasIndex(m => m.Email).IsUnique();

        // DAY 3 - stored as text ("Premium") so the DB is readable and re-ordering the enum does not corrupt data.
        builder.Property(m => m.Membership).HasConversion<string>();

        // DAY 3 (R7) - Role stored as text; PasswordHash is required (never plain text).
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.PasswordHash).IsRequired().HasMaxLength(500);

        builder.Ignore(m => m.ActiveLoanCount);
        builder.Ignore(m => m.CanBorrowMore);

        builder.HasMany(m => m.Loans)
            .WithOne(l => l.Member)
            .HasForeignKey(l => l.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}```

### 5.3 Repositories
They implement the Application interfaces with EF Core queries. Methods that load data you will change are **tracked**; read-only ones use `AsNoTracking`.

**`Persistence/Repositories/Repository.cs`**: generic base class.

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Infrastructure.Persistence.Repositories;

// DAY 3 - generic repository: Add/Remove only change the tracked state; nothing hits the database until IUnitOfWork.SaveChangesAsync.
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly LibraryDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(LibraryDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet.FindAsync([id], cancellationToken);
    }

    public virtual async Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().ToListAsync(cancellationToken);
    }

    public virtual void Add(T entity)
    {
        DbSet.Add(entity);
    }

    public virtual void Remove(T entity)
    {
        DbSet.Remove(entity);
    }
}```

**`Persistence/Repositories/BookRepository.cs`**

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Domain.Entities;
using LibraryHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Infrastructure.Persistence.Repositories;

// DAY 3 - GetWithLoansAsync is TRACKED (we will change the book); IsbnExistsAsync uses AsNoTracking (read only, cheaper).
public class BookRepository : Repository<Book>, IBookRepository
{
    public BookRepository(LibraryDbContext context) : base(context)
    {
    }

    public async Task<Book?> GetWithLoansAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(b => b.Loans)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public async Task<bool> IsbnExistsAsync(string isbn, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .AnyAsync(b => b.Isbn == isbn, cancellationToken);
    }

    public async Task<List<BookDto>> SearchAsync(string? title, int? authorId, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Include(b => b.Author)
            .Include(b => b.Loans)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(title))
        {
            query = query.Where(b => b.Title.Contains(title));
        }

        if (authorId.HasValue)
        {
            query = query.Where(b => b.AuthorId == authorId.Value);
        }

        return await query
            .Select(b => new BookDto(
                b.Id,
                b.Title,
                b.Isbn,
                b.AuthorId,
                b.Author!.Name,
                b.PublishedYear,
                b.TotalCopies,
                b.AvailableCopies))
            .ToListAsync(cancellationToken);
    }
}```

**`Persistence/Repositories/MemberRepository.cs`**

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Domain.Entities;
using LibraryHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Infrastructure.Persistence.Repositories;

// DAY 3 - GetWithActiveLoansAsync loads only the active loans, which is all Member.CanBorrowMore needs.
public class MemberRepository : Repository<Member>, IMemberRepository
{
    public MemberRepository(LibraryDbContext context) : base(context)
    {
    }

    public async Task<Member?> GetWithActiveLoansAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(m => m.Loans.Where(l => l.ReturnedAtUtc == null))
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    public async Task<Member?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Email == email.ToLowerInvariant(), cancellationToken);
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .AnyAsync(m => m.Email == email.ToLowerInvariant(), cancellationToken);
    }
}```

**`Persistence/Repositories/LoanRepository.cs`**

```csharp
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Domain.Entities;
using LibraryHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Infrastructure.Persistence.Repositories;

public class LoanRepository : Repository<Loan>, ILoanRepository
{
    public LoanRepository(LibraryDbContext context) : base(context)
    {
    }

    public async Task<Loan?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(l => l.Book)
                .ThenInclude(b => b!.Author)
            .Include(l => l.Member)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
    }

    public async Task<List<Loan>> GetActiveByMemberAsync(int memberId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(l => l.Book)
                .ThenInclude(b => b!.Author)
            .Where(l => l.MemberId == memberId && l.ReturnedAtUtc == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Loan>> SearchAsync(int? memberId, bool overdueOnly, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking()
            .Include(l => l.Book).ThenInclude(b => b!.Author)
            .Include(l => l.Member)
            .AsQueryable();
        if (memberId.HasValue) query = query.Where(l => l.MemberId == memberId.Value);
        if (overdueOnly) query = query.Where(l => l.ReturnedAtUtc == null && l.DueAtUtc < nowUtc);
        return await query.OrderBy(l => l.Id).ToListAsync(cancellationToken);
    }

    public async Task<bool> HasActiveLoanForBookAsync(int memberId, int bookId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .AnyAsync(l => l.MemberId == memberId && l.BookId == bookId && l.ReturnedAtUtc == null, cancellationToken);
    }
}```

### 5.4 Seed data

**`Persistence/LibraryDbContextSeeder.cs`**: inserts 3 authors, 6 books and 3 demo accounts when the tables are empty.

```csharp
using LibraryHub.Domain.Entities;
using LibraryHub.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Infrastructure.Persistence;

// DAY 3 - demo data. Each block runs only when its table is empty (AnyAsync check), so restarting the app never duplicates rows.
public static class LibraryDbContextSeeder
{
    public static void Seed(LibraryDbContext db)
        => SeedAsync(db).GetAwaiter().GetResult();

    public static async Task SeedAsync(LibraryDbContext db, CancellationToken ct = default)
    {
        if (!await db.Authors.AnyAsync(ct))
        {
            var authors = new Author[]
            {
                new("J.R.R. Tolkien"),
                new("Ursula K. Le Guin"),
                new("Agatha Christie")
            };
            db.Authors.AddRange(authors);
            await db.SaveChangesAsync(ct);

            var books = new Book[]
            {
                new("The Hobbit", "978-0-618-00221-0", 1937, authors[0].Id, 3),
                new("The Lord of the Rings", "978-0-618-00222-7", 1954, authors[0].Id, 2),
                new("A Wizard of Earthsea", "978-0-547-92836-4", 1968, authors[1].Id, 2),
                new("The Left Hand of Darkness", "978-0-441-00731-1", 1969, authors[1].Id, 1),
                new("Murder on the Orient Express", "978-0-06-207350-1", 1934, authors[2].Id, 4),
                new("The ABC Murders", "978-0-06-207358-7", 1936, authors[2].Id, 3)
            };
            db.Books.AddRange(books);
            await db.SaveChangesAsync(ct);
        }

        // DAY 3 (R7) - demo accounts so login can be tried immediately. DEMO PASSWORDS ONLY: never seed known passwords in production.
        if (!await db.Members.AnyAsync(m => m.Role == LibraryRole.Librarian, ct))
        {
            var hasher = new PasswordHasher<Member>();
            Member Create(string name, string email, MembershipType type, LibraryRole role, string password)
            {
                var m = new Member(name, email, type, role);
                m.SetPasswordHash(hasher.HashPassword(m, password));
                return m;
            }

            var accounts = new[]
            {
                new { Email = "librarian@libraryhub.local", Make = (Func<Member>)(() => Create("Lara Librarian", "librarian@libraryhub.local", MembershipType.Premium, LibraryRole.Librarian, "Librarian@123")) },
                new { Email = "member1@libraryhub.local", Make = (Func<Member>)(() => Create("Mia Member", "member1@libraryhub.local", MembershipType.Standard, LibraryRole.Member, "Member@123")) },
                new { Email = "member2@libraryhub.local", Make = (Func<Member>)(() => Create("Max Member", "member2@libraryhub.local", MembershipType.Premium, LibraryRole.Member, "Member@123")) }
            };
            foreach (var a in accounts)
                if (!await db.Members.AnyAsync(m => m.Email == a.Email, ct))
                    db.Members.Add(a.Make());
            await db.SaveChangesAsync(ct);
        }
    }
}
```

### 5.5 Authentication pieces

**`Authentication/JwtOptions.cs`**: settings for tokens (validated when the app starts).

```csharp
using System.ComponentModel.DataAnnotations;

namespace LibraryHub.Infrastructure.Authentication;

// DAY 3 (R7) - bound from the "Jwt" section and validated at startup. SigningKey must be >= 32 characters (HS256 needs a 256-bit key).
// The REAL key must come from user secrets / environment variable (Jwt__SigningKey), never from a committed file in production.
public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; set; } = string.Empty;
    [Required] public string Audience { get; set; } = string.Empty;
    [Required, MinLength(32)] public string SigningKey { get; set; } = string.Empty;
    [Range(1, 1440)] public int ExpiryMinutes { get; set; } = 60;
}
```

**`Authentication/JwtTokenGenerator.cs`**: builds the signed token with claims `sub`, `email`, `name`, `role`.

```csharp
using System.Text;
using LibraryHub.Application.Abstractions;
using LibraryHub.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LibraryHub.Infrastructure.Authentication;

public sealed class JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenGenerator
{
    public AccessToken Generate(Member member)
    {
        var jwt = options.Value;
        var expires = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(jwt.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Expires = expires,
            // DAY 3 (R7) - claims: sub (member id), email, name, role. The API reads "sub" as the current member id and "role" for policies.
            Claims = new Dictionary<string, object>
            {
                ["sub"] = member.Id.ToString(),
                ["email"] = member.Email,
                ["name"] = member.Name,
                ["role"] = member.Role.ToString()
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)), SecurityAlgorithms.HmacSha256)
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}
```

**`Authentication/PasswordHasher.cs`**: hashes and verifies passwords with ASP.NET Identity (never write your own crypto).

```csharp
using LibraryHub.Application.Abstractions;
using LibraryHub.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace LibraryHub.Infrastructure.Authentication;

// DAY 3 (R7) - wraps ASP.NET Identity's PasswordHasher (PBKDF2 with a random salt per password). We never write our own crypto.
public sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<Member> _inner = new();

    public string Hash(Member member, string password) => _inner.HashPassword(member, password);

    public bool Verify(Member member, string password)
    {
        // Members created without a password (empty hash) can never log in.
        if (string.IsNullOrEmpty(member.PasswordHash)) return false;
        return _inner.VerifyHashedPassword(member, member.PasswordHash, password) != PasswordVerificationResult.Failed;
    }
}
```

### 5.6 External catalogue client

**`Catalog/BookCatalogClient.cs`**: a typed `HttpClient` that returns `null` on 404.

```csharp
using System.Net;
using System.Net.Http.Json;
using LibraryHub.Application.Abstractions;

namespace LibraryHub.Infrastructure.Catalog;

public sealed class BookCatalogClient(HttpClient http) : IBookCatalogClient
{
    public async Task<CatalogInfo?> GetByIsbnAsync(string isbn, CancellationToken ct)
    {
        using var response = await http.GetAsync($"books/{Uri.EscapeDataString(isbn)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CatalogInfo>(ct);
    }
}
```

### 5.7 Registration

**`Extensions/InfrastructureServiceCollectionExtensions.cs`**: `AddInfrastructure()` registers the DbContext (scoped), the repositories, the unit of work and the auth services. **Important:** `IUnitOfWork` must resolve to the *same* DbContext instance, otherwise saving does nothing.

```csharp
using LibraryHub.Application.Abstractions;
using LibraryHub.Infrastructure.Authentication;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Domain.Entities;
using LibraryHub.Infrastructure.Persistence;
using LibraryHub.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryHub.Infrastructure.Extensions;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // DAY 3 - AddDbContext registers the context as Scoped (one per request). Singleton would share one non-thread-safe context between all requests.
        services.AddDbContext<LibraryDbContext>((sp, options) =>
        {
            options.UseSqlite(configuration.GetConnectionString("Default"));
            options.UseSeeding((db, _) => LibraryDbContextSeeder.Seed((LibraryDbContext)db));
            options.UseAsyncSeeding(async (db, _, ct) =>
                await LibraryDbContextSeeder.SeedAsync((LibraryDbContext)db, ct));
        });

        // DAY 3 - IMPORTANT: resolve the SAME context instance. "AddScoped<IUnitOfWork, LibraryDbContext>()" would create a second context, and SaveChanges on it would save nothing.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<LibraryDbContext>());

        // DAY 3 - repository interfaces live in Application (the inner layer) and are implemented here, so Application does not depend on EF Core (dependency inversion).
        // DAY 3 (R7) - JWT settings validated at startup; hasher and token generator implement the Application interfaces.
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddScoped<IPasswordHasher, LibraryHub.Infrastructure.Authentication.PasswordHasher>();
        services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();

        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<IRepository<Author>, Repository<Author>>();

        return services;
    }
}```

### Folder structure now

```
src/LibraryHub.Infrastructure/
├── LibraryHub.Infrastructure.csproj
├── Extensions/       InfrastructureServiceCollectionExtensions.cs
├── Authentication/   JwtOptions, JwtTokenGenerator, PasswordHasher
├── Catalog/          BookCatalogClient.cs
└── Persistence/
    ├── LibraryDbContext.cs
    ├── LibraryDbContextSeeder.cs
    ├── Configurations/  Author, Book, Loan, Member
    └── Repositories/    Repository, BookRepository, MemberRepository, LoanRepository
    (Migrations/ is created later by a command)
```

### Check
```bash
dotnet build src/LibraryHub.Infrastructure
```

---

## Part 6: Api project (HTTP layer and Program.cs)

Folder: `src/LibraryHub.Api/`. The template already created `Program.cs`, the two `appsettings` files and `launchSettings.json`. You will **replace** them and add the new folders.

```bash
cd src/LibraryHub.Api
mkdir -p Options Middleware Filters ExceptionHandling Authorization Extensions Controllers
cd ../..
```

### 6.1 Options

**`Options/LibrarySettings.cs`**: typed, validated settings (`AppName`, `LoanPeriodDays`).

```csharp
using System.ComponentModel.DataAnnotations;

namespace LibraryHub.Api.Options;

// DAY 1 - Options class: DataAnnotations describe the valid values; ValidateDataAnnotations() in Program.cs enforces them at startup.
public class LibrarySettings
{
    public const string SectionName = "LibrarySettings";

    [Required]
    public string AppName { get; set; } = string.Empty;

    [Range(1, 60)]
    public int LoanPeriodDays { get; set; } = 14;
}   ```

### 6.2 Middleware and filter

**`Middleware/CorrelationIdMiddleware.cs`**: gives every request an id (header `X-Correlation-Id`) and adds it to the logs. Registered **first**.

```csharp
using Serilog.Context;

namespace LibraryHub.Api.Middleware;

// DAY 2 (R6) - gives every request an id: reuse the caller's X-Correlation-Id (so a trace can span several services) or create one.
// Written to TraceIdentifier (shown in ProblemDetails), the response header and Serilog LogContext (so every log line of the request has it).
public class CorrelationIdMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault()
                            ?? Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Response.Headers["X-Correlation-Id"] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}

public static class CorrelationIdExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
        => app.UseMiddleware<CorrelationIdMiddleware>();
}   ```

**`Middleware/RequestTimingMiddleware.cs`**: adds the `X-Elapsed-Ms` response header.

```csharp
using System.Diagnostics;

namespace LibraryHub.Api.Middleware;

// DAY 1 - measures how long the request took and returns it as X-Elapsed-Ms.
// The header is set in Response.OnStarting because headers cannot be changed after the response body has started; code after "await next" would be too late.
public class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;

    public RequestTimingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, TimeProvider timeProvider)
    {
        var stopwatch = Stopwatch.StartNew();
        context.Response.OnStarting(() =>
        {
            stopwatch.Stop();
            context.Response.Headers["X-Elapsed-Ms"] = ((long)stopwatch.Elapsed.TotalMilliseconds).ToString();
            return Task.CompletedTask;
        });
        await _next(context);
    }
}

public static class RequestTimingExtensions
{
    public static IApplicationBuilder UseRequestTiming(this IApplicationBuilder app)
        => app.UseMiddleware<RequestTimingMiddleware>();
}```

**`Filters/ActionTimingFilter.cs`**: logs how long each controller action took (needs MVC info, so it is a filter, not middleware).

```csharp
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LibraryHub.Api.Filters;

// DAY 2 - action filter (not middleware) because it needs MVC information: the controller action name. Middleware only knows the URL path.
public class ActionTimingFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var sw = Stopwatch.StartNew();
        await next();
        sw.Stop();

        var action = context.ActionDescriptor.RouteValues["action"] ?? "unknown";
        context.HttpContext.RequestServices
            .GetRequiredService<ILogger<ActionTimingFilter>>()
            .LogInformation("Action {Action} completed in {ElapsedMs} ms", action, sw.ElapsedMilliseconds);
    }
}       ```

### 6.3 Global error handling

**`ExceptionHandling/GlobalExceptionHandler.cs`**: the one place that converts exceptions into HTTP answers (400 / 401 / 404 / 409 / 500) as `ProblemDetails` JSON. The 500 case shows a generic message and logs the real error.

```csharp
using FluentValidation;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.ExceptionHandling;

// DAY 4 - ONE place that turns exceptions into HTTP answers (RFC 9457 ProblemDetails). Replaces the Day 2/3 try/catch middleware.
// The 500 branch logs the real exception but sends only a generic message, so internals (messages, stack traces) are never leaked to clients.
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        ProblemDetails problem;
        switch (exception)
        {
            case ValidationException ve:
                problem = new HttpValidationProblemDetails(
                    ve.Errors.GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray()))
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed"
                };
                break;
            case LibraryRuleException lre:
                problem = Create(StatusCodes.Status400BadRequest, "Business rule violated", lre.Message);
                break;
            case UnauthorizedException ue:
                problem = Create(StatusCodes.Status401Unauthorized, "Unauthorized", ue.Message);
                break;
            case NotFoundException nf:
                problem = Create(StatusCodes.Status404NotFound, "Not found", nf.Message);
                break;
            case ConflictException ce:
                problem = Create(StatusCodes.Status409Conflict, "Conflict", ce.Message);
                break;
            default:
                logger.LogError(exception, "Unhandled exception for {Path}", httpContext.Request.Path);
                problem = Create(StatusCodes.Status500InternalServerError, "Server error",
                    "An unexpected error occurred.");
                break;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static ProblemDetails Create(int status, string title, string detail)
        => new() { Status = status, Title = title, Detail = detail };
}
```

### 6.4 Authorization

**`Authorization/Authorization.cs`**: the policy names, helpers to read the current user, and the handler that implements "owner or librarian".

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace LibraryHub.Api.Authorization;

public static class Policies
{
    // DAY 3 (R8) - role based: only users whose "role" claim is Librarian.
    public const string LibrarianOnly = "LibrarianOnly";

    // DAY 3 (R8) - resource based: the owner of the resource OR a Librarian.
    public const string OwnerOrLibrarian = "OwnerOrLibrarian";
}

public static class Roles
{
    public const string Librarian = "Librarian";
}

public static class CurrentUser
{
    // DAY 3 (R7) - MapInboundClaims = false, so the token's "sub" claim keeps its name and holds the member id.
    public static int? MemberId(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirstValue("sub"), out var id) ? id : null;

    public static bool IsLibrarian(this ClaimsPrincipal user) => user.IsInRole(Roles.Librarian);
}

/// <summary>The resource being protected: "something that belongs to this member" (a loan, a member's loan list, a borrow request).</summary>
public record MemberResource(int MemberId);

public class LoanOperationRequirement : IAuthorizationRequirement;

// DAY 3 (R8) - why a handler and not just a role/policy: the rule depends on DATA ("is loan.MemberId the caller?"),
// which a role cannot know. The controller loads the resource first and then asks IAuthorizationService.
public class LoanAuthorizationHandler : AuthorizationHandler<LoanOperationRequirement, MemberResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, LoanOperationRequirement requirement, MemberResource resource)
    {
        if (context.User.IsLibrarian() || context.User.MemberId() == resource.MemberId)
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
```

**`Extensions/AuthExtensions.cs`**: configures JWT validation and the policies. The **fallback policy** makes every endpoint require a login unless marked `[AllowAnonymous]`.

```csharp
using LibraryHub.Api.Authorization;
using LibraryHub.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace LibraryHub.Api.Extensions;

public static class AuthExtensions
{
    public static IServiceCollection AddLibraryAuth(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // DAY 3 (R7) - configured from JwtOptions so the issuer/audience/key used to VALIDATE tokens are exactly the ones used to CREATE them.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;        // keep "sub"/"role" names as they are in the token
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
            });

        services.AddAuthorization(options =>
        {
            // DAY 3 (R8) - SECURE BY DEFAULT: every endpoint needs a logged-in user unless it says [AllowAnonymous].
            // Forgetting an attribute then leaves an endpoint locked instead of open.
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            options.AddPolicy(Policies.LibrarianOnly, p => p.RequireRole(Roles.Librarian));
            options.AddPolicy(Policies.OwnerOrLibrarian, p => p.RequireAuthenticatedUser().AddRequirements(new LoanOperationRequirement()));
        });
        services.AddSingleton<IAuthorizationHandler, LoanAuthorizationHandler>();
        return services;
    }
}
```

### 6.5 Service registration helpers

**`Extensions/ServiceCollectionExtensions.cs`**: `AddLibraryServices`, `AddErrorHandling` (ProblemDetails + traceId), `AddLibraryHealthChecks`, and `AddBookCatalog` (typed client with retry/timeouts).

```csharp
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
```

### 6.6 Controllers
Controllers are **thin**: they only call `sender.Send(...)` and turn the result into HTTP. No business logic, no `try/catch`.

**`Controllers/AuthController.cs`**: login and register (anonymous).

```csharp
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Auth.Login;
using LibraryHub.Application.Features.Auth.Register;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

// DAY 3 (R8) - the only controller open to anonymous callers: you cannot have a token before you log in.
[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public class AuthController(ISender sender) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginCommand command, CancellationToken ct)
        => Ok(await sender.Send(command, ct));

    [HttpPost("register")]
    public async Task<ActionResult<MemberDto>> Register([FromBody] RegisterCommand command, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await sender.Send(command, ct));
}
```

**`Controllers/BooksController.cs`**

```csharp
using LibraryHub.Application.Abstractions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Books.CreateBook;
using LibraryHub.Application.Features.Books.DeleteBook;
using LibraryHub.Application.Features.Books.GetBookById;
using LibraryHub.Application.Features.Books.GetBookCatalog;
using LibraryHub.Application.Features.Books.GetBooks;
using LibraryHub.Application.Features.Books.UpdateBook;
using LibraryHub.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/books")]
// DAY 2 - thin controller: no business rules, no entities returned. DAY 4 - injects ISender (not handlers): the controller only knows "send a request", so handlers can change freely and behaviors apply automatically. No try/catch: GlobalExceptionHandler does it.
public class BooksController(ISender sender) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookDto>> GetBook(int id, CancellationToken ct)
        => Ok(await sender.Send(new GetBookByIdQuery(id), ct));

    [HttpGet("{id:int}/catalog")]
    public async Task<ActionResult<CatalogInfo>> GetCatalog(int id, CancellationToken ct)
        => Ok(await sender.Send(new GetBookCatalogQuery(id), ct));

    [HttpGet]
    public async Task<ActionResult<PagedResponse<BookDto>>> GetBooks(
        [FromQuery] string? search,
        [FromQuery] int? authorId,
        [FromQuery] bool availableOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sort = null,
        CancellationToken ct = default)
        => Ok(await sender.Send(new GetBooksQuery(search, authorId, availableOnly, page, pageSize, sort), ct));

    [HttpPost]
    [Authorize(Policy = Policies.LibrarianOnly)]   // DAY 3 (R8) - only librarians change the catalogue
    public async Task<ActionResult<BookDto>> CreateBook([FromBody] CreateBookCommand command, CancellationToken ct)
    {
        var book = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetBook), new { id = book.Id }, book);
    }

    public record UpdateBookBody(string Title, int AuthorId, int PublishedYear, int TotalCopies);

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.LibrarianOnly)]
    public async Task<ActionResult<BookDto>> UpdateBook(int id, [FromBody] UpdateBookBody body, CancellationToken ct)
        => Ok(await sender.Send(new UpdateBookCommand(id, body.Title, body.AuthorId, body.PublishedYear, body.TotalCopies), ct));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.LibrarianOnly)]
    public async Task<IActionResult> DeleteBook(int id, CancellationToken ct)
    {
        await sender.Send(new DeleteBookCommand(id), ct);
        return NoContent();
    }
}
```

**`Controllers/AuthorsController.cs`**

```csharp
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Authors.GetAuthorById;
using LibraryHub.Application.Features.Authors.GetAuthors;
using LibraryHub.Application.Features.Books.GetBooks;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/authors")]
// DAY 2/4 - see BooksController.
public class AuthorsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AuthorDto>>> GetAuthors(CancellationToken ct)
        => Ok(await sender.Send(new GetAuthorsQuery(), ct));

    // DAY 2 (R5) - single author, 404 when unknown.
    [HttpGet("{authorId:int}")]
    public async Task<ActionResult<AuthorDto>> GetAuthor(int authorId, CancellationToken ct)
        => Ok(await sender.Send(new GetAuthorByIdQuery(authorId), ct));

    [HttpGet("{authorId:int}/books")]
    public async Task<ActionResult<List<BookDto>>> GetBooksByAuthor(int authorId, CancellationToken ct)
    {
        var page = await sender.Send(new GetBooksQuery(AuthorId: authorId, PageSize: 50), ct);
        return Ok(page.Items);
    }
}
```

**`Controllers/MembersController.cs`**

```csharp
using LibraryHub.Api.Authorization;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Loans.GetActiveLoans;
using LibraryHub.Application.Features.Members.CreateMember;
using LibraryHub.Application.Features.Members.GetMembers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/members")]
// DAY 2/4 - see BooksController. DAY 3 (R8) - member management is for librarians; a member can only see their OWN loans.
public class MembersController(ISender sender, IAuthorizationService authorization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Policies.LibrarianOnly)]
    public async Task<ActionResult<List<MemberDto>>> GetMembers(CancellationToken ct)
        => Ok(await sender.Send(new GetMembersQuery(), ct));

    [HttpPost]
    [Authorize(Policy = Policies.LibrarianOnly)]
    public async Task<ActionResult<MemberDto>> CreateMember([FromBody] CreateMemberCommand command, CancellationToken ct)
    {
        var member = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetMembers), new { id = member.Id }, member);
    }

    [HttpGet("{id:int}/loans")]
    public async Task<ActionResult<List<LoanDto>>> GetLoansForMember(int id, CancellationToken ct)
    {
        var allowed = await authorization.AuthorizeAsync(User, new MemberResource(id), Policies.OwnerOrLibrarian);
        return allowed.Succeeded ? Ok(await sender.Send(new GetActiveLoansQuery(id), ct)) : Forbid();
    }
}
```

**`Controllers/LoansController.cs`**: also does the "own loans only" check with `IAuthorizationService`.

```csharp
using LibraryHub.Api.Authorization;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Loans.BorrowBook;
using LibraryHub.Application.Features.Loans.GetActiveLoans;
using LibraryHub.Application.Features.Loans.GetLoanById;
using LibraryHub.Application.Features.Loans.GetLoans;
using LibraryHub.Application.Features.Loans.ReturnBook;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/loans")]
// DAY 2/4 - see BooksController. POST returns 201 + Location (CreatedAtAction) because a new resource was created.
// DAY 3 (R8) - logged-in users only (fallback policy). "Own loans only" is checked per request with IAuthorizationService.
public class LoansController(ISender sender, IAuthorizationService authorization) : ControllerBase
{
    private async Task<bool> CanAccessAsync(int memberId)
        => (await authorization.AuthorizeAsync(User, new MemberResource(memberId), Policies.OwnerOrLibrarian)).Succeeded;

    // DAY 2 (R5) - GET /api/loans?memberId=&overdueOnly=
    // DAY 3 (R8) - a Member only ever sees their own loans; a Librarian can list everyone's.
    [HttpGet]
    public async Task<ActionResult<List<LoanDto>>> GetLoans([FromQuery] int? memberId, [FromQuery] bool overdueOnly = false, CancellationToken ct = default)
    {
        if (!User.IsLibrarian())
        {
            if (memberId.HasValue && !await CanAccessAsync(memberId.Value)) return Forbid();
            memberId = User.MemberId();
        }
        return Ok(await sender.Send(new GetLoansQuery(memberId, overdueOnly), ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoanDto>> GetLoan(int id, CancellationToken ct)
    {
        var loan = await sender.Send(new GetLoanByIdQuery(id), ct);   // 404 first if it does not exist
        return await CanAccessAsync(loan.MemberId) ? Ok(loan) : Forbid();
    }

    [HttpPost]
    public async Task<ActionResult<LoanDto>> CreateLoan([FromBody] BorrowBookCommand command, CancellationToken ct)
    {
        // DAY 3 (R8) - a Member may only borrow for themselves; a Librarian may borrow on behalf of anyone.
        if (!await CanAccessAsync(command.MemberId)) return Forbid();
        var loan = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetLoan), new { id = loan.Id }, loan);
    }

    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<LoanDto>> ReturnLoan(int id, CancellationToken ct)
    {
        var loan = await sender.Send(new GetLoanByIdQuery(id), ct);
        if (!await CanAccessAsync(loan.MemberId)) return Forbid();
        return Ok(await sender.Send(new ReturnBookCommand(id), ct));
    }

    [HttpGet("member/{memberId:int}/active")]
    public async Task<ActionResult<List<LoanDto>>> GetActiveLoansForMember(int memberId, CancellationToken ct)
        => await CanAccessAsync(memberId) ? Ok(await sender.Send(new GetActiveLoansQuery(memberId), ct)) : Forbid();
}
```

### 6.7 `Program.cs` (the entry point; replace the whole file)
It has three phases: (1) register services on the `builder`, (2) `Build()`, (3) add middleware **in the right order** and map endpoints, then `Run()`.

```csharp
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

app.Run();   ```

Why the middleware order matters:
1. `UseCorrelationId` first, so everything after it (logs, errors) has the id.
2. `UseSerilogRequestLogging` logs each request.
3. `UseExceptionHandler` catches exceptions from everything below.
4. `UseRequestTiming` measures time.
5. `UseAuthentication` **before** `UseAuthorization` (who are you, then what may you do), both before the endpoints.

### 6.8 Configuration files (replace the template versions)

**`appsettings.json`**

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "Default": "Data Source=libraryhub.db"
  },
  "AllowedHosts": "*",
  "BookCatalog": { "BaseUrl": "http://localhost:5090/fake-catalog/" },
  "Jwt": {
    "Issuer": "LibraryHub",
    "Audience": "LibraryHub.Clients",
    "ExpiryMinutes": 60
  },
  "LibrarySettings": {
    "AppName": "LibraryHub",
    "LoanPeriodDays": 14
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.AspNetCore": "Warning"
      }
    },
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "File",
        "Args": {
          "path": "logs/libraryhub-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 7
        }
      },
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "{Timestamp:HH:mm:ss} [{Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}"
        }
      }
    ]
  }
}
```

**`appsettings.Development.json`**: only used when `ASPNETCORE_ENVIRONMENT=Development`. Contains SQL logging and a **development-only** JWT key (for real use put the key in user secrets or the `Jwt__SigningKey` environment variable).

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
,
  "Jwt": {
    "SigningKey": "DEV-ONLY-signing-key-change-me-0123456789-abcdef"
  }
}
```

**`Properties/launchSettings.json`**: sets the URL `http://localhost:5090` and the Development environment.

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
"http": {
  "commandName": "Project",
  "dotnetRunMessages": true,
  "applicationUrl": "http://localhost:5090",
  "launchBrowser": false,
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    },
    "https": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "https://localhost:7007;http://localhost:5140",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

### Folder structure now (complete source)

```
LibraryHub/
├── LibraryHub.slnx
├── Directory.Build.props
├── Directory.Packages.props
└── src/
    ├── LibraryHub.Domain/           Enums, Exceptions, Entities
    ├── LibraryHub.Application/      Abstractions, Dtos, Mappings, Common, Features, DependencyInjection.cs
    ├── LibraryHub.Infrastructure/   Persistence, Authentication, Catalog, Extensions
    └── LibraryHub.Api/
        ├── Program.cs
        ├── appsettings.json, appsettings.Development.json
        ├── Properties/launchSettings.json
        ├── Options/            LibrarySettings.cs
        ├── Middleware/         CorrelationIdMiddleware.cs, RequestTimingMiddleware.cs
        ├── Filters/            ActionTimingFilter.cs
        ├── ExceptionHandling/  GlobalExceptionHandler.cs
        ├── Authorization/      Authorization.cs
        ├── Extensions/         AuthExtensions.cs, ServiceCollectionExtensions.cs
        └── Controllers/        Auth, Books, Authors, Members, Loans
```

### Check
```bash
dotnet build LibraryHub.slnx       # must say: Build succeeded, 0 Warning(s)
```

---

## Part 7: Create the database migration and run

A **migration** is a C# file that describes the database schema. EF Core runs it to create the tables.

### Commands

```bash
# 1. Create the first migration (run from the LibraryHub root folder)
dotnet ef migrations add InitialCreate -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api -o Persistence/Migrations

# 2. Start the API (the DB is created and seeded automatically in Development)
dotnet run --project src/LibraryHub.Api --launch-profile http
```

What the options mean:
- `-p` = the **project that contains the DbContext** (Infrastructure)
- `-s` = the **startup project** (Api; it provides configuration and the connection string)
- `-o` = output folder, relative to `-p`

Read the generated migration (`src/LibraryHub.Infrastructure/Persistence/Migrations/..._InitialCreate.cs`): find the unique indexes on `Isbn` and `Email` and the `onDelete` settings. Examiners like to ask about it.

On first run, `Program.cs` calls `MigrateAsync()` (creates `libraryhub.db` and tables) and the seeder adds the demo data.

### Folder structure after running

```
src/LibraryHub.Infrastructure/Persistence/Migrations/   ← NEW (InitialCreate + snapshot)
src/LibraryHub.Api/libraryhub.db                        ← NEW (SQLite database file)
src/LibraryHub.Api/logs/libraryhub-<date>.log           ← NEW (log file)
```

(Do not commit `bin/`, `obj/`, `*.db` or `logs/`; use a `.gitignore`.)

### Other EF commands you should know

```bash
dotnet ef migrations add <Name> -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api -o Persistence/Migrations   # new migration after changing an entity
dotnet ef database update          -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api                          # apply migrations manually
dotnet ef migrations remove        -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api                          # undo the last migration (if not applied)
dotnet ef migrations has-pending-model-changes -p src/LibraryHub.Infrastructure -s src/LibraryHub.Api              # "did I forget a migration?"
```
To reset the database: stop the app, delete `src/LibraryHub.Api/libraryhub.db*`, run again.

---

## Part 8: Try the API

With the app running (`http://localhost:5090`):

- **Docs page:** open http://localhost:5090/scalar
- **Health:** http://localhost:5090/health/live and http://localhost:5090/health/ready
- **Ping:** http://localhost:5090/ping

### Log in (demo accounts)

| Email | Password | Role |
|---|---|---|
| `librarian@libraryhub.local` | `Librarian@123` | Librarian |
| `member1@libraryhub.local` | `Member@123` | Member (Standard) |
| `member2@libraryhub.local` | `Member@123` | Member (Premium) |

```bash
# 1. Log in and copy the "token" value from the answer
curl -X POST http://localhost:5090/api/auth/login -H "Content-Type: application/json" -d '{"email":"member1@libraryhub.local","password":"Member@123"}'

# 2. Use the token (replace <TOKEN>)
curl http://localhost:5090/api/books -H "Authorization: Bearer <TOKEN>"
curl "http://localhost:5090/api/books?sort=-year&pageSize=2" -H "Authorization: Bearer <TOKEN>"
curl http://localhost:5090/api/books/9999 -H "Authorization: Bearer <TOKEN>"          # 404
```

### What results to expect (these are exam favourites)

| Request | Expected |
|---|---|
| `GET /api/books` with no token | **401** |
| login with a wrong password | **401** `Invalid email or password.` (same text for an unknown email) |
| member calls `POST /api/books` | **403** |
| librarian calls `POST /api/books` with a valid body | **201** + real `id` |
| `POST /api/books` with empty title and ISBN `"123"` | **400** with `errors.Title` and `errors.Isbn` |
| `POST /api/books` with an existing ISBN | **400** `errors.Isbn` |
| `GET /api/books/9999` | **404** ProblemDetails with `traceId` |
| `POST /api/loans` with `"days": 45` | **400** |
| `POST /api/loans` without days | **201**, due in 14 days |
| borrow a book with 0 copies left | **400** "Business rule violated" |
| return the same loan twice | **200**, then **409** |
| `GET /api/books?pageSize=500` | **400** |
| member2 reads member1's loan | **403** |

You can save these requests in a `.http` file (VS Code *REST Client* extension) or use the Scalar page.

---

## Part 9: What each lab day added

Use this to explain *why* things exist.

| Day | Topic | What was added | Where |
|---|---|---|---|
| **1** | Foundations | Solution, `Directory.Build.props`, Options pattern with startup validation, DI lifetimes, keyed late-fee policies, `RequestTimingMiddleware`, `/ping`, Serilog | `Options/`, `Middleware/`, `LateFees/`, `appsettings.json` |
| **2** | Web API | Controllers, DTOs, ProblemDetails, OpenAPI + Scalar, correlation id middleware, action filter, paging/filter/sort (allow-list) | `Controllers/`, `Dtos/`, `Filters/`, `Middleware/` |
| **3** | EF Core + Clean Architecture + JWT | 4 projects, rich entities, DbContext, configurations, migrations, seeding, repositories, unit of work, JWT login, roles, "own loans only" | `Domain/`, `Infrastructure/`, `Authorization/` |
| **4** | CQRS | MediatR commands/queries, pipeline behaviors, FluentValidation, `GlobalExceptionHandler`, health checks, typed HttpClient with resilience | `Features/`, `Common/Behaviors/`, `ExceptionHandling/` |

---

## Part 10: Common errors and fixes

| Error / symptom | Cause | Fix |
|---|---|---|
| `dotnet: command not found` | .NET SDK not installed / not on PATH | install .NET 10 SDK, reopen the terminal |
| `The type or namespace name 'X' could not be found` | missing `using`, missing project reference, or missing package | add the `using`; check `dotnet add ... reference ...`; check the package is in `.csproj` and `Directory.Packages.props` |
| `NU1008: Projects that use central package version management should not define the version on the PackageReference` | `Version="..."` inside a `.csproj` | remove the version there; keep it only in `Directory.Packages.props` |
| `NU1010: ... PackageReference items that do not define a corresponding PackageVersion` | package referenced but no `<PackageVersion>` | add the line in `Directory.Packages.props` |
| `NU1109: Detected package downgrade` | a pinned version is lower than what another package needs | raise the version in `Directory.Packages.props` |
| `No migrations configuration type was found` / `Unable to create a DbContext` | wrong `-p` / `-s`, or no `Microsoft.EntityFrameworkCore.Design` in Api | use `-p src/LibraryHub.Infrastructure -s src/LibraryHub.Api`; make sure Api references the Design package |
| `Your startup project doesn't reference Microsoft.EntityFrameworkCore.Design` | package missing in Api | add it (Part 2) |
| `SQLite Error 1: 'no such table'` | database not created | run in Development (migrates on start) or `dotnet ef database update ...`; delete `libraryhub.db` and retry |
| Saving does nothing / ids stay 0 | `IUnitOfWork` registered as a *new* `LibraryDbContext` | register `services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<LibraryDbContext>());` |
| Everything returns 401 even with a token | `UseAuthorization` before `UseAuthentication`, or the signing key / issuer differ | check the order in `Program.cs`; check the `Jwt` section |
| `Jwt:SigningKey ... must be at least 32` on startup | key too short or missing | set a key of 32+ characters (Development file, user secrets, or `Jwt__SigningKey`) |
| `No handler was found for request` | handlers are in another assembly than the one passed to `RegisterServicesFromAssembly` | use `typeof(DependencyInjection).Assembly` (the Application assembly) |
| `Cannot consume scoped service from singleton` | a singleton depends on a scoped service (e.g. DbContext) | make the consumer scoped |
| `Address already in use` | port 5090 busy | stop the other instance (`taskkill /F /IM LibraryHub.Api.exe` on Windows) or change the URL |
| Build error about `Microsoft.OpenApi` / vulnerability warnings | outdated transitive packages | keep the pinned versions in `Directory.Packages.props` |

---

## Part 11: Command cheat sheet and exam tips

### Everyday commands

```bash
dotnet --version                                  # which SDK
dotnet new sln -n Name                            # new solution
dotnet new classlib -n Name -o src/Name           # new library
dotnet new web -n Name -o src/Name                # new empty web app
dotnet sln add src/Name                           # add project to solution
dotnet add src/A reference src/B                  # A may use B
dotnet add src/A package PackageName --version X  # add NuGet package
dotnet restore                                    # download packages
dotnet build LibraryHub.slnx                      # compile everything
dotnet run --project src/LibraryHub.Api --launch-profile http   # run the API
dotnet list LibraryHub.slnx package --vulnerable --include-transitive  # security check
dotnet tool install --global dotnet-ef            # install EF tool (once)
```

### Suggested order if you must do it under time pressure
1. Part 1 (commands) → Part 2 (props + csproj). Build.
2. **Domain** (entities + `Book.Lend`). Build.
3. **Application** minimum: repository interfaces, `IUnitOfWork`, DTOs, `CreateBook`, `GetBookById`, `BorrowBook`, `DependencyInjection.cs`. Build.
4. **Infrastructure**: DbContext, configurations, repositories, `AddInfrastructure`. Build.
5. **Api**: `Program.cs`, `BooksController`, `LoansController`, `GlobalExceptionHandler`. Build.
6. Migration + run + test with Scalar/curl.
7. Add the rest (validators, behaviors, auth, health checks) one piece at a time, building after each.

### What an examiner is likely to ask (short answers)
- **Why four projects?** Dependencies point inward so the business rules do not depend on the database or web framework.
- **Why interfaces in Application?** Application says what it needs; Infrastructure supplies it (dependency inversion) and it can be faked in tests.
- **Why is the DbContext scoped?** One short-lived, non-thread-safe unit of work per request.
- **Command vs query?** A command changes data; a query only reads.
- **Why behaviors in the order Logging → Validation → Transaction?** Log everything, reject bad input before opening a transaction, wrap only the handler in the transaction.
- **Validator rule or domain rule?** Input shape/format = validator; "no copies left" or "Standard member max 3 loans" = domain.
- **401 vs 403?** 401 = not logged in or bad credentials; 403 = logged in but not allowed.
- **Why can't "members only return their own loans" be a role?** It depends on data (who owns the loan), so it needs a resource-based check (`IAuthorizationService` + handler).
- **Why never return `exception.Message` in a 500?** It leaks internals; log the real error, send a generic message with a `traceId`.
- **Why is MediatR 12.5.0?** Last Apache-2.0 version; newer versions need a commercial licence.
- **Why retry a GET but not a POST?** GET is idempotent; repeating a POST can create the same thing twice.

### Finally
Practise this guide **once end to end** on an empty folder before the exam. The commands in Parts 1, 2 and 7 are the ones people forget most. Good luck!
