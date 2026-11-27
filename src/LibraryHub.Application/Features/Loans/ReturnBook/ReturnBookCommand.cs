using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Enums;
using MediatR;

namespace LibraryHub.Application.Features.Loans.ReturnBook;

public record ReturnBookCommand(int LoanId) : IRequest<LoanDto>, ITransactionalCommand;

// DAY 4 - "already returned" is a CONFLICT with the current state of the loan -> ConflictException -> 409 (not a rule of the book itself).
public sealed class ReturnBookCommandHandler(ILoanRepository loans, TimeProvider timeProvider)
    : IRequestHandler<ReturnBookCommand, LoanDto>
{
    public async Task<LoanDto> Handle(ReturnBookCommand request, CancellationToken ct)
    {
        var loan = await loans.GetByIdWithDetailsAsync(request.LoanId, ct)
            ?? throw new NotFoundException($"Loan {request.LoanId} not found.");
        if (loan.ReturnedAtUtc != null)
            throw new ConflictException($"Loan {request.LoanId} has already been returned.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var fee = 0m;
        if (now > loan.DueAtUtc)
        {
            var daysOverdue = (int)Math.Ceiling((now - loan.DueAtUtc).TotalDays);
            fee = daysOverdue * (loan.Member?.Membership == MembershipType.Premium ? 0.50m : 1.00m);
        }
        loan.Return(now, fee);
        return loan.ToDto();
    }
}
