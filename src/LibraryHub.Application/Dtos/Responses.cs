namespace LibraryHub.Application.Dtos;

public record BookDto(int Id, string Title, string Isbn, int AuthorId, string AuthorName, int PublishedYear, int TotalCopies, int AvailableCopies);

public record AuthorDto(int Id, string Name);

public record MemberDto(int Id, string Name, string Membership);

public record LoanDto(int Id, int BookId, string BookTitle, int MemberId, string MemberName,
    DateTime BorrowedAtUtc, DateTime DueAtUtc, DateTime? ReturnedAtUtc, decimal? Fee, bool IsOverdue);

public record PagedResponse<T>(List<T> Items, int Page, int PageSize, int TotalCount);

// DAY 4 - Login result: the JWT and when it expires.
public record LoginResponse(string Token, DateTime ExpiresAtUtc);