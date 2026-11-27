using FluentValidation;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Application.Dtos;
using MediatR;

namespace LibraryHub.Application.Features.Books.GetBooks;

public record GetBooksQuery(string? Search = null, int? AuthorId = null, bool AvailableOnly = false, int Page = 1, int PageSize = 10, string? Sort = null)
    : IRequest<PagedResponse<BookDto>>;

public sealed class GetBooksQueryHandler(IBookRepository books) : IRequestHandler<GetBooksQuery, PagedResponse<BookDto>>
{
    public async Task<PagedResponse<BookDto>> Handle(GetBooksQuery request, CancellationToken ct)
    {
        var all = await books.SearchAsync(request.Search, request.AuthorId, ct);
        if (request.AvailableOnly) all = all.Where(b => b.AvailableCopies > 0).ToList();

        // DAY 2 (R4) - sort is an ALLOW-LIST: only these four values are understood, anything else falls back to Id.
        // The client never chooses a property name, so there is nothing to inject and nothing to crash on.
        IEnumerable<BookDto> sorted = request.Sort?.ToLowerInvariant() switch
        {
            "title" => all.OrderBy(b => b.Title),
            "-title" => all.OrderByDescending(b => b.Title),
            "year" => all.OrderBy(b => b.PublishedYear),
            "-year" => all.OrderByDescending(b => b.PublishedYear),
            _ => all.OrderBy(b => b.Id)
        };

        // Order -> THEN page; TotalCount is taken before paging.
        var items = sorted
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();
        return new PagedResponse<BookDto>(items, request.Page, request.PageSize, all.Count);
    }
}

public sealed class GetBooksQueryValidator : AbstractValidator<GetBooksQuery>
{
    public GetBooksQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
    }
}
