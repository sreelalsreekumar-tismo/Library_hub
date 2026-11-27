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
}