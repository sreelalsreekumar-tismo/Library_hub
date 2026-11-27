using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions.Persistence;

public interface ILoanRepository : IRepository<Loan>
{
    Task<Loan?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<List<Loan>> GetActiveByMemberAsync(int memberId, CancellationToken cancellationToken = default);
    // DAY 2 (R5) - filter loans by member and/or overdue (filtering happens in SQL).
    Task<List<Loan>> SearchAsync(int? memberId, bool overdueOnly, DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<bool> HasActiveLoanForBookAsync(int memberId, int bookId, CancellationToken cancellationToken = default);
}