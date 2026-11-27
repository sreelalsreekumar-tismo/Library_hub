using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Loans.BorrowBook;
using LibraryHub.Application.Features.Loans.GetActiveLoans;
using LibraryHub.Application.Features.Loans.GetLoanById;
using LibraryHub.Application.Features.Loans.ReturnBook;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/loans")]
// DAY 2/4 - see BooksController. POST returns 201 + Location (CreatedAtAction) because a new resource was created.
public class LoansController(ISender sender) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoanDto>> GetLoan(int id, CancellationToken ct)
        => Ok(await sender.Send(new GetLoanByIdQuery(id), ct));

    [HttpPost]
    public async Task<ActionResult<LoanDto>> CreateLoan([FromBody] BorrowBookCommand command, CancellationToken ct)
    {
        var loan = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetLoan), new { id = loan.Id }, loan);
    }

    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<LoanDto>> ReturnLoan(int id, CancellationToken ct)
        => Ok(await sender.Send(new ReturnBookCommand(id), ct));

    [HttpGet("member/{memberId:int}/active")]
    public async Task<ActionResult<List<LoanDto>>> GetActiveLoansForMember(int memberId, CancellationToken ct)
        => Ok(await sender.Send(new GetActiveLoansQuery(memberId), ct));
}
