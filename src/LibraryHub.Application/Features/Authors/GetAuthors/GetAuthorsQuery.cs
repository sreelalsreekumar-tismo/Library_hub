using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using MediatR;

namespace LibraryHub.Application.Features.Authors.GetAuthors;

public record GetAuthorsQuery : IRequest<List<AuthorDto>>;

public sealed class GetAuthorsQueryHandler(IRepository<Author> authors) : IRequestHandler<GetAuthorsQuery, List<AuthorDto>>
{
    public async Task<List<AuthorDto>> Handle(GetAuthorsQuery request, CancellationToken ct)
        => (await authors.GetAllAsync(ct)).Select(a => a.ToDto()).ToList();
}
