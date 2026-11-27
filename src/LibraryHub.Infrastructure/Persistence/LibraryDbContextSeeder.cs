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
