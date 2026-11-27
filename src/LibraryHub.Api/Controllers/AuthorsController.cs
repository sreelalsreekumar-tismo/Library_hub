using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Authors.GetAuthors;
using LibraryHub.Application.Features.Books.GetBooks;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/authors")]
// DAY 2/4 - see BooksController.
public class AuthorsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AuthorDto>>> GetAuthors(CancellationToken ct)
        => Ok(await sender.Send(new GetAuthorsQuery(), ct));

    [HttpGet("{authorId:int}/books")]
    public async Task<ActionResult<List<BookDto>>> GetBooksByAuthor(int authorId, CancellationToken ct)
    {
        var page = await sender.Send(new GetBooksQuery(AuthorId: authorId, PageSize: 50), ct);
        return Ok(page.Items);
    }
}
