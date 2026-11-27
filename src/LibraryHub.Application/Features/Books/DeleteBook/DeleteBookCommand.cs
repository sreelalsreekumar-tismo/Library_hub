using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using MediatR;

namespace LibraryHub.Application.Features.Books.DeleteBook;

public record DeleteBookCommand(int Id) : IRequest, ITransactionalCommand;

public sealed class DeleteBookCommandHandler(IBookRepository books) : IRequestHandler<DeleteBookCommand>
{
    public async Task Handle(DeleteBookCommand request, CancellationToken ct)
    {
        var book = await books.GetWithLoansAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");
        if (book.Loans.Any(l => l.ReturnedAtUtc == null))
            throw new ConflictException("Book has active loans and cannot be deleted.");
        books.Remove(book);
    }
}
