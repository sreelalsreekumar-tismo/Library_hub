using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Loans.GetLoanById;

public record GetLoanByIdQuery(int Id) : IRequest<LoanDto>;

public sealed class GetLoanByIdQueryHandler(ILoanRepository loans) : IRequestHandler<GetLoanByIdQuery, LoanDto>
{
    public async Task<LoanDto> Handle(GetLoanByIdQuery request, CancellationToken ct)
        => (await loans.GetByIdWithDetailsAsync(request.Id, ct)
            ?? throw new NotFoundException($"Loan {request.Id} not found.")).ToDto();
}
