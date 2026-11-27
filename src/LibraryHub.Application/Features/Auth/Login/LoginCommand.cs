using FluentValidation;
using LibraryHub.Application.Abstractions;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using MediatR;

namespace LibraryHub.Application.Features.Auth.Login;

// DAY 4 - Login is a command (it "does" something) but NOT an ITransactionalCommand: it changes no data, so no transaction is needed.
public record LoginCommand(string Email, string Password) : IRequest<LoginResponse>;

public sealed class LoginCommandHandler(IMemberRepository members, IPasswordHasher hasher, ITokenGenerator tokens)
    : IRequestHandler<LoginCommand, LoginResponse>
{
    // DAY 3/4 - the SAME message for "unknown email" and "wrong password": the caller must not be able to find out which emails are registered.
    private const string InvalidCredentials = "Invalid email or password.";

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken ct)
    {
        var member = await members.GetByEmailAsync(request.Email, ct)
            ?? throw new UnauthorizedException(InvalidCredentials);

        if (!hasher.Verify(member, request.Password))
            throw new UnauthorizedException(InvalidCredentials);

        var token = tokens.Generate(member);
        return new LoginResponse(token.Token, token.ExpiresAtUtc);
    }
}

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}
