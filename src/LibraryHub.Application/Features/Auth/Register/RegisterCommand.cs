using FluentValidation;
using LibraryHub.Application.Abstractions;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using LibraryHub.Domain.Enums;
using MediatR;

namespace LibraryHub.Application.Features.Auth.Register;

public record RegisterCommand(string Name, string Email, string Password)
    : IRequest<MemberDto>, ITransactionalCommand;

public sealed class RegisterCommandHandler(IMemberRepository members, IPasswordHasher hasher, IUnitOfWork unitOfWork)
    : IRequestHandler<RegisterCommand, MemberDto>
{
    public async Task<MemberDto> Handle(RegisterCommand request, CancellationToken ct)
    {
        if (await members.EmailExistsAsync(request.Email, ct))
            throw new ConflictException($"A member with email {request.Email} already exists.");

        // DAY 3 (R7) - self-registration ALWAYS creates a Standard Member. A caller can never choose to be a Librarian.
        var member = new Member(request.Name, request.Email, MembershipType.Standard, LibraryRole.Member);
        member.SetPasswordHash(hasher.Hash(member, request.Password));
        members.Add(member);
        await unitOfWork.SaveChangesAsync(ct);
        return member.ToDto();
    }
}

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(100);
    }
}
