using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions.Persistence;

public interface IMemberRepository : IRepository<Member>
{
    Task<Member?> GetWithActiveLoansAsync(int id, CancellationToken cancellationToken = default);
    Task<Member?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
}