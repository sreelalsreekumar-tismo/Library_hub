using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using MediatR;

namespace LibraryHub.Application.Features.Books.UpdateBook;

public record UpdateBookCommand(int Id, string Title, int AuthorId, int PublishedYear, int TotalCopies)
    : IRequest<BookDto>, ITransactionalCommand;

public sealed class UpdateBookCommandHandler(IBookRepository books, IRepository<Author> authors)
    : IRequestHandler<UpdateBookCommand, BookDto>
{
    public async Task<BookDto> Handle(UpdateBookCommand request, CancellationToken ct)
    {
        var book = await books.GetWithLoansAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");
        var author = await authors.GetByIdAsync(request.AuthorId, ct)
            ?? throw new NotFoundException($"Author {request.AuthorId} not found.");

        book.Update(request.Title, author.Id, request.PublishedYear, request.TotalCopies);
        var dto = book.ToDto();
        return dto with { AuthorName = author.Name };
    }
}

public sealed class UpdateBookCommandValidator : AbstractValidator<UpdateBookCommand>
{
    public UpdateBookCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AuthorId).GreaterThan(0);
        RuleFor(x => x.TotalCopies).InclusiveBetween(1, 50);
        RuleFor(x => x.PublishedYear).InclusiveBetween(1450, timeProvider.GetUtcNow().Year);
    }
}
