using LibraryHub.Application.Abstractions;
using LibraryHub.Application.Dtos;
using LibraryHub.Application.Features.Books.CreateBook;
using LibraryHub.Application.Features.Books.DeleteBook;
using LibraryHub.Application.Features.Books.GetBookById;
using LibraryHub.Application.Features.Books.GetBookCatalog;
using LibraryHub.Application.Features.Books.GetBooks;
using LibraryHub.Application.Features.Books.UpdateBook;
using LibraryHub.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryHub.Api.Controllers;

[ApiController]
[Route("api/books")]
// DAY 2 - thin controller: no business rules, no entities returned. DAY 4 - injects ISender (not handlers): the controller only knows "send a request", so handlers can change freely and behaviors apply automatically. No try/catch: GlobalExceptionHandler does it.
public class BooksController(ISender sender) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookDto>> GetBook(int id, CancellationToken ct)
        => Ok(await sender.Send(new GetBookByIdQuery(id), ct));

    [HttpGet("{id:int}/catalog")]
    public async Task<ActionResult<CatalogInfo>> GetCatalog(int id, CancellationToken ct)
        => Ok(await sender.Send(new GetBookCatalogQuery(id), ct));

    [HttpGet]
    public async Task<ActionResult<PagedResponse<BookDto>>> GetBooks(
        [FromQuery] string? search,
        [FromQuery] int? authorId,
        [FromQuery] bool availableOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sort = null,
        CancellationToken ct = default)
        => Ok(await sender.Send(new GetBooksQuery(search, authorId, availableOnly, page, pageSize, sort), ct));

    [HttpPost]
    [Authorize(Policy = Policies.LibrarianOnly)]   // DAY 3 (R8) - only librarians change the catalogue
    public async Task<ActionResult<BookDto>> CreateBook([FromBody] CreateBookCommand command, CancellationToken ct)
    {
        var book = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetBook), new { id = book.Id }, book);
    }

    public record UpdateBookBody(string Title, int AuthorId, int PublishedYear, int TotalCopies);

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.LibrarianOnly)]
    public async Task<ActionResult<BookDto>> UpdateBook(int id, [FromBody] UpdateBookBody body, CancellationToken ct)
        => Ok(await sender.Send(new UpdateBookCommand(id, body.Title, body.AuthorId, body.PublishedYear, body.TotalCopies), ct));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.LibrarianOnly)]
    public async Task<IActionResult> DeleteBook(int id, CancellationToken ct)
    {
        await sender.Send(new DeleteBookCommand(id), ct);
        return NoContent();
    }
}
