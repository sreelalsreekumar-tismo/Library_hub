using LibraryHub.Application.Dtos;
using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Mappings;

public static class EntityMappings
{
    public static BookDto ToDto(this Book book)
    {
        var activeLoans = book.Loans.Count(l => l.ReturnedAtUtc == null);
        return new BookDto(
            book.Id,
            book.Title,
            book.Isbn,
            book.AuthorId,
            book.Author?.Name ?? "Unknown",
            book.PublishedYear,
            book.TotalCopies,
            book.TotalCopies - activeLoans);
    }

    public static AuthorDto ToDto(this Author author)
        => new(author.Id, author.Name);

    public static MemberDto ToDto(this Member member)
        => new(member.Id, member.Name, member.Membership.ToString());

    public static LoanDto ToDto(this Loan loan)
    {
        return new LoanDto(
            loan.Id,
            loan.BookId,
            loan.Book?.Title ?? "Unknown",
            loan.MemberId,
            loan.Member?.Name ?? "Unknown",
            loan.BorrowedAtUtc,
            loan.DueAtUtc,
            loan.ReturnedAtUtc,
            loan.Fee,
            loan.ReturnedAtUtc == null && loan.DueAtUtc < DateTime.UtcNow);
    }
}