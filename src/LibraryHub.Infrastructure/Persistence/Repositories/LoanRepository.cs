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
                .ThenInclude(b => b.Author)
            .Include(l => l.Member)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
    }

    public async Task<List<Loan>> GetActiveByMemberAsync(int memberId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(l => l.Book)
                .ThenInclude(b => b.Author)
            .Where(l => l.MemberId == memberId && l.ReturnedAtUtc == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasActiveLoanForBookAsync(int memberId, int bookId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .AnyAsync(l => l.MemberId == memberId && l.BookId == bookId && l.ReturnedAtUtc == null, cancellationToken);
    }
}