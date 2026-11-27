using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Domain.Entities;
using MediatR;

namespace LibraryHub.Application.Features.Books.CreateBook;

public record CreateBookCommand(string Title, string Isbn, int AuthorId, int PublishedYear, int TotalCopies)
    : IRequest<BookDto>, ITransactionalCommand;

public sealed class CreateBookCommandHandler(
    IBookRepository books,
    IRepository<Author> authors,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateBookCommand, BookDto>
{
    public async Task<BookDto> Handle(CreateBookCommand request, CancellationToken ct)
    {
        var author = await authors.GetByIdAsync(request.AuthorId, ct)
            ?? throw new NotFoundException($"Author {request.AuthorId} not found.");

        var book = new Book(request.Title, request.Isbn, request.PublishedYear, author.Id, request.TotalCopies);
        books.Add(book);
        // DAY 4 - the handler saves once so the database generates the real Id for the response; TransactionBehavior then saves again (no-op) and commits.
        await unitOfWork.SaveChangesAsync(ct); // generates the real Id; commit happens in TransactionBehavior

        return new BookDto(book.Id, book.Title, book.Isbn, book.AuthorId, author.Name,
            book.PublishedYear, book.TotalCopies, book.TotalCopies);
    }
}

// DAY 4 - validator = input shape/format rules + the ISBN uniqueness check (MustAsync). Cascade.Stop avoids hitting the DB when the format is already wrong.
// TimeProvider (not DateTime.Now) so the "current year" rule can be tested with a fake clock.
public sealed class CreateBookCommandValidator : AbstractValidator<CreateBookCommand>
{
    public CreateBookCommandValidator(IBookRepository books, TimeProvider timeProvider)
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);

        RuleFor(x => x.Isbn)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Matches(@"^\d{13}$").WithMessage("ISBN must be exactly 13 digits.")
            .MustAsync(async (isbn, ct) => !await books.IsbnExistsAsync(isbn, ct))
            .WithMessage("A book with this ISBN already exists.");

        RuleFor(x => x.AuthorId).GreaterThan(0);
        RuleFor(x => x.TotalCopies).InclusiveBetween(1, 50);
        RuleFor(x => x.PublishedYear).InclusiveBetween(1450, timeProvider.GetUtcNow().Year);
    }
}
