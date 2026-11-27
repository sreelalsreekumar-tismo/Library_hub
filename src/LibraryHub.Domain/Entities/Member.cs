using LibraryHub.Domain.Enums;

namespace LibraryHub.Domain.Entities;

// DAY 3 - Standard = 3 and Premium = 5 active loans is decided here (CanBorrowMore). It is a domain rule, so it is NOT a FluentValidation rule (Day 4).
public class Member
{
    // DAY 3 - private list + read-only view: outside code cannot add/remove loans directly, it must go through Book.Lend. EF finds the "_loans" backing field by convention.
    private readonly List<Loan> _loans = new();

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public MembershipType Membership { get; private set; }

    // DAY 3 (R7) - authentication data. Only the HASH is stored, never the password itself.
    public string PasswordHash { get; private set; } = string.Empty;
    public LibraryRole Role { get; private set; } = LibraryRole.Member;

    public IReadOnlyCollection<Loan> Loans => _loans.AsReadOnly();
    public int ActiveLoanCount => _loans.Count(l => l.ReturnedAtUtc == null);
    public bool CanBorrowMore => ActiveLoanCount < (Membership == MembershipType.Premium ? 5 : 3);
    public bool HasActiveLoanFor(int bookId) => _loans.Any(l => l.ReturnedAtUtc == null && l.BookId == bookId);

    private Member() { }
    public Member(string name, string email, MembershipType membership, LibraryRole role = LibraryRole.Member)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required.");
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email required.");
        Name = name.Trim();
        Email = email.Trim().ToLowerInvariant();
        Membership = membership;
        Role = role;
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash required.");
        PasswordHash = passwordHash;
    }

    internal void AddLoan(Loan loan) => _loans.Add(loan);
}
