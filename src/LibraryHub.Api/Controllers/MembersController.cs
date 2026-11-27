using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Loans.GetActiveLoans;
using LibraryHub.Application.Features.Members.CreateMember;
using LibraryHub.Application.Features.Members.GetMembers;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/members")]
// DAY 2/4 - see BooksController.
public class MembersController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<MemberDto>>> GetMembers(CancellationToken ct)
        => Ok(await sender.Send(new GetMembersQuery(), ct));

    [HttpPost]
    public async Task<ActionResult<MemberDto>> CreateMember([FromBody] CreateMemberCommand command, CancellationToken ct)
    {
        var member = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetMembers), new { id = member.Id }, member);
    }

    [HttpGet("{id:int}/loans")]
    public async Task<ActionResult<List<LoanDto>>> GetLoansForMember(int id, CancellationToken ct)
        => Ok(await sender.Send(new GetActiveLoansQuery(id), ct));
}
