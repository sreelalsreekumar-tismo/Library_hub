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
}