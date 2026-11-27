using System.Net;
using System.Net.Http.Json;
using LibraryHub.Application.Abstractions;

namespace LibraryHub.Infrastructure.Catalog;

public sealed class BookCatalogClient(HttpClient http) : IBookCatalogClient
{
    public async Task<CatalogInfo?> GetByIsbnAsync(string isbn, CancellationToken ct)
    {
        using var response = await http.GetAsync($"books/{Uri.EscapeDataString(isbn)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CatalogInfo>(ct);
    }
}
