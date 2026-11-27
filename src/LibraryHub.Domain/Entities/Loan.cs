using LibraryHub.Domain.Exceptions;

namespace LibraryHub.Domain.Entities;

// DAY 3 - Return() refuses a second return (LibraryRuleException) as a last line of defence; the Day 4 handler checks first and throws ConflictException (409).
public class Loan
{
    public int Id { get; private set; }
    public int BookId { get; private set; }
    public Book? Book { get; private set; }
    public int MemberId { get; private set; }
    public Member? Member { get; private set; }
    public DateTime BorrowedAtUtc { get; private set; }
    public DateTime DueAtUtc { get; private set; }
    public DateTime? ReturnedAtUtc { get; private set; }
    public decimal Fee { get; private set; }

    private Loan() { }
    public Loan(int bookId, int memberId, DateTime borrowedAtUtc, int loanDays = 14)
    {
        BookId = bookId;
        MemberId = memberId;
        BorrowedAtUtc = borrowedAtUtc;
        DueAtUtc = borrowedAtUtc.AddDays(loanDays);
    }

    public void Return(DateTime nowUtc, decimal fee = 0)
    {
        if (ReturnedAtUtc != null) throw new LibraryRuleException("Loan already returned.");
        ReturnedAtUtc = nowUtc;
        Fee = fee;
    }
}