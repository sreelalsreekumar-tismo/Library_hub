using LibraryHub.Domain.Entities;

namespace LibraryHub.Domain.Entities;

public class Author
{
    private readonly List<Book> _books = new();
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public IReadOnlyCollection<Book> Books => _books.AsReadOnly();

    private Author() { }
    public Author(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required.");
        if (name.Length > 150) throw new ArgumentException("Name max 150.");
        Name = name.Trim();
    }
}