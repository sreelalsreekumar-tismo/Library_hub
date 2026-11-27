using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions.Persistence;

public interface ILoanRepository : IRepository<Loan>
{
    Task<Loan?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<List<Loan>> GetActiveByMemberAsync(int memberId, CancellationToken cancellationToken = default);
    Task<bool> HasActiveLoanForBookAsync(int memberId, int bookId, CancellationToken cancellationToken = default);
}