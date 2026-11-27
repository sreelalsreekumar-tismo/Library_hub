using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using LibraryHub.Domain.Enums;
using MediatR;

namespace LibraryHub.Application.Features.Members.CreateMember;

public record CreateMemberCommand(string Name, string Email, MembershipType Membership)
    : IRequest<MemberDto>, ITransactionalCommand;

public sealed class CreateMemberCommandHandler(IMemberRepository members, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateMemberCommand, MemberDto>
{
    public async Task<MemberDto> Handle(CreateMemberCommand request, CancellationToken ct)
    {
        if (await members.EmailExistsAsync(request.Email, ct))
            throw new ConflictException($"A member with email {request.Email} already exists.");

        var member = new Member(request.Name, request.Email, request.Membership);
        members.Add(member);
        await unitOfWork.SaveChangesAsync(ct);
        return member.ToDto();
    }
}

public sealed class CreateMemberCommandValidator : AbstractValidator<CreateMemberCommand>
{
    public CreateMemberCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Membership).IsInEnum();
    }
}
