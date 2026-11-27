namespace LibraryHub.Application.Abstractions;

public record CatalogInfo(string Isbn, string? Publisher, int? Pages);

public interface IBookCatalogClient
{
    /// <summary>Returns null when the catalogue does not know the ISBN (404).</summary>
    Task<CatalogInfo?> GetByIsbnAsync(string isbn, CancellationToken ct);
}
