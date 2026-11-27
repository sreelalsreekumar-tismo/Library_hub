using LibraryHub.Domain.Enums;

namespace LibraryHub.Domain.Entities;

// DAY 3 - Standard = 3 and Premium = 5 active loans is decided here (CanBorrowMore). It is a domain rule, so it is NOT a FluentValidation rule (Day 4).
public class Member
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public MembershipType Membership { get; private set; }
    public ICollection<Loan> Loans { get; private set; } = new List<Loan>();
    public int ActiveLoanCount => Loans.Count(l => l.ReturnedAtUtc == null);
    public bool CanBorrowMore => ActiveLoanCount < (Membership == MembershipType.Premium ? 5 : 3);
    public bool HasActiveLoanFor(int bookId) => Loans.Any(l => l.ReturnedAtUtc == null && l.BookId == bookId);

    private Member() { }
    public Member(string name, string email, MembershipType membership)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required.");
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email required.");
        Name = name.Trim();
        Email = email.Trim().ToLowerInvariant();
        Membership = membership;
    }

    internal void AddLoan(Loan loan) => Loans.Add(loan);
}