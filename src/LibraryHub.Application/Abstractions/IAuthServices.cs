using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Abstractions;

// DAY 3 (R7) - Application only knows these small interfaces; Infrastructure implements them with ASP.NET Identity's hasher and JWT.
public interface IPasswordHasher
{
    string Hash(Member member, string password);
    bool Verify(Member member, string password);
}

public record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenGenerator
{
    AccessToken Generate(Member member);
}
