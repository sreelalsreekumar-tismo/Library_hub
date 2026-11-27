using LibraryHub.Domain.Entities;
using LibraryHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Infrastructure.Persistence;

// DAY 3 - demo data. Runs only when the database is empty (AnyAsync check), so restarting the app never duplicates rows.
public static class LibraryDbContextSeeder
{
    public static void Seed(LibraryDbContext db)
        => SeedAsync(db).GetAwaiter().GetResult();

    public static async Task SeedAsync(LibraryDbContext db, CancellationToken ct = default)
    {
        if (await db.Authors.AnyAsync(ct))
            return;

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
}
