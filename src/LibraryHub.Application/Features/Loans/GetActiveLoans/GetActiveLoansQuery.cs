using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Loans.GetActiveLoans;

public record GetActiveLoansQuery(int MemberId) : IRequest<List<LoanDto>>;

public sealed class GetActiveLoansQueryHandler(ILoanRepository loans) : IRequestHandler<GetActiveLoansQuery, List<LoanDto>>
{
    public async Task<List<LoanDto>> Handle(GetActiveLoansQuery request, CancellationToken ct)
        => (await loans.GetActiveByMemberAsync(request.MemberId, ct)).Select(l => l.ToDto()).ToList();
}
