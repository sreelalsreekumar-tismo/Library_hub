using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Loans.BorrowBook;

// DAY 4 - Days is nullable: not sent = default 14; the validator only checks it when provided (.When).
public record BorrowBookCommand(int BookId, int MemberId, int? Days = null)
    : IRequest<LoanDto>, ITransactionalCommand;

public sealed class BorrowBookCommandHandler(
    ILoanRepository loans,
    IBookRepository books,
    IMemberRepository members,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<BorrowBookCommand, LoanDto>
{
    public async Task<LoanDto> Handle(BorrowBookCommand request, CancellationToken ct)
    {
        var book = await books.GetWithLoansAsync(request.BookId, ct)
            ?? throw new NotFoundException($"Book {request.BookId} not found.");
        var member = await members.GetWithActiveLoansAsync(request.MemberId, ct)
            ?? throw new NotFoundException($"Member {request.MemberId} not found.");

        var loan = book.Lend(member, timeProvider.GetUtcNow().UtcDateTime, request.Days ?? 14);
        loans.Add(loan);
        await unitOfWork.SaveChangesAsync(ct);

        var withDetails = await loans.GetByIdWithDetailsAsync(loan.Id, ct) ?? loan;
        return withDetails.ToDto();
    }
}

// DAY 4 - only checks the request itself. "No copies", "3/5 loans" and "already has this book" stay in the domain (Book.Lend) because they depend on current data and must always hold.
public sealed class BorrowBookCommandValidator : AbstractValidator<BorrowBookCommand>
{
    public BorrowBookCommandValidator()
    {
        RuleFor(x => x.BookId).GreaterThan(0);
        RuleFor(x => x.MemberId).GreaterThan(0);
        RuleFor(x => x.Days).InclusiveBetween(1, 30).When(x => x.Days.HasValue);
    }
}
