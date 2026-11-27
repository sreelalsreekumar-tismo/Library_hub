using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Common.Exceptions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Mappings;
using LibraryHub.Domain.Entities;
using MediatR;

namespace LibraryHub.Application.Features.Authors.GetAuthorById;

public record GetAuthorByIdQuery(int Id) : IRequest<AuthorDto>;

public sealed class GetAuthorByIdQueryHandler(IRepository<Author> authors) : IRequestHandler<GetAuthorByIdQuery, AuthorDto>
{
    public async Task<AuthorDto> Handle(GetAuthorByIdQuery request, CancellationToken ct)
        => (await authors.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException($"Author {request.Id} not found.")).ToDto();
}
