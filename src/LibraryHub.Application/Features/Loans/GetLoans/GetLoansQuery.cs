using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Loans.GetLoans;

// DAY 2 (R5) - GET /api/loans?memberId=&overdueOnly=
public record GetLoansQuery(int? MemberId = null, bool OverdueOnly = false) : IRequest<List<LoanDto>>;

public sealed class GetLoansQueryHandler(ILoanRepository loans, TimeProvider timeProvider)
    : IRequestHandler<GetLoansQuery, List<LoanDto>>
{
    public async Task<List<LoanDto>> Handle(GetLoansQuery request, CancellationToken ct)
    {
        var found = await loans.SearchAsync(request.MemberId, request.OverdueOnly, timeProvider.GetUtcNow().UtcDateTime, ct);
        return found.Select(l => l.ToDto()).ToList();
    }
}
