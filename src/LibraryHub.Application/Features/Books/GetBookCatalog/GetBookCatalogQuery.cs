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
