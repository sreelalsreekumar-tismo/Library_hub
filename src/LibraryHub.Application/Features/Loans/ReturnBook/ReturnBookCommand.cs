using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Common.LateFees;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryHub.Application.Features.Loans.ReturnBook;

public record ReturnBookCommand(int LoanId) : IRequest<LoanDto>, ITransactionalCommand;

// DAY 4 - "already returned" is a CONFLICT with the current state of the loan -> ConflictException -> 409 (not a rule of the book itself).
// DAY 1 - the fee comes from the keyed late-fee policy that matches the member's membership.
public sealed class ReturnBookCommandHandler(
    ILoanRepository loans,
    TimeProvider timeProvider,
    [FromKeyedServices(LateFeePolicyKeys.Standard)] ILateFeePolicy standardFees,
    [FromKeyedServices(LateFeePolicyKeys.Premium)] ILateFeePolicy premiumFees)
    : IRequestHandler<ReturnBookCommand, LoanDto>
{
    public async Task<LoanDto> Handle(ReturnBookCommand request, CancellationToken ct)
    {
        var loan = await loans.GetByIdWithDetailsAsync(request.LoanId, ct)
            ?? throw new NotFoundException($"Loan {request.LoanId} not found.");
        if (loan.ReturnedAtUtc != null)
            throw new ConflictException($"Loan {request.LoanId} has already been returned.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var policy = loan.Member?.Membership == MembershipType.Premium ? premiumFees : standardFees;
        loan.Return(now, policy.Calculate(loan, now));
        return loan.ToDto();
    }
}
