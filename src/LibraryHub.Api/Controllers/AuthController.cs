using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Auth.Login;
using LibraryHub.Application.Features.Auth.Register;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

// DAY 3 (R8) - the only controller open to anonymous callers: you cannot have a token before you log in.
[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public class AuthController(ISender sender) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginCommand command, CancellationToken ct)
        => Ok(await sender.Send(command, ct));

    [HttpPost("register")]
    public async Task<ActionResult<MemberDto>> Register([FromBody] RegisterCommand command, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await sender.Send(command, ct));
}
