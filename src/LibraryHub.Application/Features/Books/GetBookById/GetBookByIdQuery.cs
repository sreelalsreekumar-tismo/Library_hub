using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Books.GetBookById;

public record GetBookByIdQuery(int Id) : IRequest<BookDto>;

public sealed class GetBookByIdQueryHandler(IBookRepository books) : IRequestHandler<GetBookByIdQuery, BookDto>
{
    public async Task<BookDto> Handle(GetBookByIdQuery request, CancellationToken ct)
    {
        var book = await books.GetWithLoansAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");
        return book.ToDto();
    }
}
