using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using MediatR;

namespace LibraryHub.Application.Features.Members.GetMembers;

public record GetMembersQuery : IRequest<List<MemberDto>>;

public sealed class GetMembersQueryHandler(IMemberRepository members) : IRequestHandler<GetMembersQuery, List<MemberDto>>
{
    public async Task<List<MemberDto>> Handle(GetMembersQuery request, CancellationToken ct)
        => (await members.GetAllAsync(ct)).Select(m => m.ToDto()).ToList();
}
