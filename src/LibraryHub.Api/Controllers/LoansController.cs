using LibraryHub.Api.Authorization;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Loans.BorrowBook;
using LibraryHub.Application.Features.Loans.GetActiveLoans;
using LibraryHub.Application.Features.Loans.GetLoanById;
using LibraryHub.Application.Features.Loans.GetLoans;
using LibraryHub.Application.Features.Loans.ReturnBook;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/loans")]
// DAY 2/4 - see BooksController. POST returns 201 + Location (CreatedAtAction) because a new resource was created.
// DAY 3 (R8) - logged-in users only (fallback policy). "Own loans only" is checked per request with IAuthorizationService.
public class LoansController(ISender sender, IAuthorizationService authorization) : ControllerBase
{
    private async Task<bool> CanAccessAsync(int memberId)
        => (await authorization.AuthorizeAsync(User, new MemberResource(memberId), Policies.OwnerOrLibrarian)).Succeeded;

    // DAY 2 (R5) - GET /api/loans?memberId=&overdueOnly=
    // DAY 3 (R8) - a Member only ever sees their own loans; a Librarian can list everyone's.
    [HttpGet]
    public async Task<ActionResult<List<LoanDto>>> GetLoans([FromQuery] int? memberId, [FromQuery] bool overdueOnly = false, CancellationToken ct = default)
    {
        if (!User.IsLibrarian())
        {
            if (memberId.HasValue && !await CanAccessAsync(memberId.Value)) return Forbid();
            memberId = User.MemberId();
        }
        return Ok(await sender.Send(new GetLoansQuery(memberId, overdueOnly), ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoanDto>> GetLoan(int id, CancellationToken ct)
    {
        var loan = await sender.Send(new GetLoanByIdQuery(id), ct);   // 404 first if it does not exist
        return await CanAccessAsync(loan.MemberId) ? Ok(loan) : Forbid();
    }

    [HttpPost]
    public async Task<ActionResult<LoanDto>> CreateLoan([FromBody] BorrowBookCommand command, CancellationToken ct)
    {
        // DAY 3 (R8) - a Member may only borrow for themselves; a Librarian may borrow on behalf of anyone.
        if (!await CanAccessAsync(command.MemberId)) return Forbid();
        var loan = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetLoan), new { id = loan.Id }, loan);
    }

    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<LoanDto>> ReturnLoan(int id, CancellationToken ct)
    {
        var loan = await sender.Send(new GetLoanByIdQuery(id), ct);
        if (!await CanAccessAsync(loan.MemberId)) return Forbid();
        return Ok(await sender.Send(new ReturnBookCommand(id), ct));
    }

    [HttpGet("member/{memberId:int}/active")]
    public async Task<ActionResult<List<LoanDto>>> GetActiveLoansForMember(int memberId, CancellationToken ct)
        => await CanAccessAsync(memberId) ? Ok(await sender.Send(new GetActiveLoansQuery(memberId), ct)) : Forbid();
}
