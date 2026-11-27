using LibraryHub.Domain.Enums;
using LibraryHub.Domain.Exceptions;

namespace LibraryHub.Domain.Entities;

// DAY 3 - rich domain entity: private setters + validating constructor, so a Book can never be in an invalid state. Rules live here, not in services.
public class Book
{
    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Isbn { get; private set; } = string.Empty;
    public int PublishedYear { get; private set; }
    public int AuthorId { get; private set; }
    public Author? Author { get; private set; }
    public int TotalCopies { get; private set; }
    // DAY 3 - private list + read-only view (see Member).
    private readonly List<Loan> _loans = new();
    public IReadOnlyCollection<Loan> Loans => _loans.AsReadOnly();
    public int AvailableCopies => TotalCopies - _loans.Count(l => l.ReturnedAtUtc == null);

    private Book() { }
    public Book(string title, string isbn, int publishedYear, int authorId, int totalCopies)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title required.");
        if (string.IsNullOrWhiteSpace(isbn)) throw new ArgumentException("Isbn required.");
        if (totalCopies < 1) throw new ArgumentOutOfRangeException(nameof(totalCopies));
        Title = title.Trim();
        Isbn = isbn.Trim();
        PublishedYear = publishedYear;
        AuthorId = authorId;
        TotalCopies = totalCopies;
    }

    // DAY 4 - added for UpdateBook: the entity stays in control of its own data (no public setters).
    public void Update(string title, int authorId, int publishedYear, int totalCopies)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title required.");
        var active = _loans.Count(l => l.ReturnedAtUtc == null);
        if (totalCopies < active)
            throw new LibraryRuleException($"Cannot reduce copies below the {active} currently on loan.");
        Title = title.Trim();
        AuthorId = authorId;
        PublishedYear = publishedYear;
        TotalCopies = totalCopies;
    }

    // DAY 3/4 - the business rules (no copy left, member limit, same book twice) live in the entity, so they cannot be bypassed by any caller.
    // They throw LibraryRuleException -> GlobalExceptionHandler turns it into 400 "Business rule violated". Days (Day 4) is passed in, default 14.
    public Loan Lend(Member member, DateTime nowUtc, int loanDays = 14)
    {
        if (AvailableCopies <= 0) throw new LibraryRuleException("No copies available.");
        if (!member.CanBorrowMore) throw new LibraryRuleException("Member at loan limit.");
        if (member.HasActiveLoanFor(Id)) throw new LibraryRuleException("Member already has this book.");
        var loan = new Loan(Id, member.Id, nowUtc, loanDays);
        _loans.Add(loan);
        member.AddLoan(loan);
        return loan;
    }
}