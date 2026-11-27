using LibraryHub.Application.Dtos;
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions.Persistence;

public interface IBookRepository : IRepository<Book>
{
    Task<Book?> GetWithLoansAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> IsbnExistsAsync(string isbn, CancellationToken cancellationToken = default);
    Task<List<BookDto>> SearchAsync(string? title, int? authorId, CancellationToken cancellationToken = default);
}